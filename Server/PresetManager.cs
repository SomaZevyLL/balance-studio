using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record PresetPayload
{
    public Dictionary<string, GemOverride>? Gems { get; init; }
    public AwakenedDropConfig? Awakened { get; init; }
    public Dictionary<string, UniqueOverride>? Uniques { get; init; }
    public IdolBalanceConfig? Idols { get; init; }
    public LootBalanceConfig? Loot { get; init; }
    public ExcitingBalanceConfig? Exciting { get; init; }
    public PassiveTreesConfig? Trees { get; init; }
    public GambaBalanceConfig? Gamba { get; init; }
    public CosmeticsPetsConfig? Cosmetics { get; init; }
    public CraftingPoolsConfig? Crafting { get; init; }
    public LeagueMechanicsConfig? Leagues { get; init; }
    public DifficultyCampaignConfig? Difficulty { get; init; } // Combined legacy exports and league profiles
    public MonsterDifficultyConfig? Monsters { get; init; }
    public CampaignProgressionConfig? Campaign { get; init; }
    public ParagonConfig? Paragon { get; init; }
    public SkipCampaignConfig? SkipCampaign { get; init; }
    public AfflictionConfig? Affliction { get; init; }
    public FastCampaignConfig? FastCampaign { get; init; }
    public ConvenienceConfig? Qol { get; init; }
    public ChallengesConfig? Challenges { get; init; }
    public LadderConfig? Ladder { get; init; }
    public ChatHubConfig? ChatHub { get; init; }
    public DropFeedConfig? DropFeed { get; init; }
    public DeathRecapConfig? DeathRecap { get; init; }
    public TreeMultipliersConfig? TreeMultipliers { get; init; }
    public AutomationConfig? Automation { get; init; }
    public ItemRulesConfig? ItemRules { get; init; }
    public TargetedDropsConfig? Targeted { get; init; }
    public CurrencyExchangeConfig? CurrencyExchange { get; init; }
    public LabEnchantOrbConfig? LabEnchantOrb { get; init; }
    public CadiroFatedConfig? CadiroFated { get; init; }
    public MirageRestoredConfig? MirageRestored { get; init; }
    public V14Config? V14 { get; init; }
}

public sealed record StoredPreset
{
    public string Id { get; init; } = "";
    public string Scope { get; init; } = "";
    public string Name { get; init; } = "";
    public string? NameEn { get; init; }
    public string? Description { get; init; }
    public string? DescriptionEn { get; init; }
    public bool BuiltIn { get; init; }
    public string UpdatedAt { get; init; } = "";
    public PresetPayload Data { get; init; } = new();
}

public sealed class PresetManager
{
    public static readonly string PresetsFilePath = Path.Combine("data", "mods", "balance-studio-presets.json");

    public static readonly HashSet<string> ValidScopes = new(StringComparer.OrdinalIgnoreCase)
    {
        "gems", "uniques", "idols", "loot", "exciting", "gamba", "cosmetics", "crafting", "leagues", "difficulty", "campaign", "skipcampaign", "affliction", "cadiro", "mirage", "fastcampaign", "challenges", "ladder", "trees", "all",
    };

    internal static bool Allows(string scope, string field) =>
        scope == "all" || field.Equals(scope, StringComparison.OrdinalIgnoreCase)
        || (field.Equals(nameof(PresetPayload.V14), StringComparison.OrdinalIgnoreCase) && ValidScopes.Contains(scope))
        || (scope, field.ToLowerInvariant()) is ("gems", "awakened") or ("difficulty", "monsters")
            or ("campaign", "paragon" or "qol" or "treemultipliers") or ("gamba", "currencyexchange")
            or ("crafting", "labenchantorb") or ("cadiro", "cadirofated") or ("mirage", "miragerestored");

    static PresetPayload Project(string scope, PresetPayload data)
    {
        var result = new PresetPayload();
        foreach (var field in typeof(PresetPayload).GetProperties())
        {
            if (field.Name == nameof(PresetPayload.V14))
            {
                var projectedV14 = V14Registry.Shared.ProjectForPresetScope(scope, data.V14);
                if (projectedV14 is not null) field.SetValue(result, projectedV14);
                continue;
            }
            if (field.Name == nameof(PresetPayload.Cosmetics))
            {
                if (Allows(scope, field.Name) && data.Cosmetics is not null)
                    field.SetValue(result, BalanceStudioState.NormalizeCosmetics(data.Cosmetics));
                continue;
            }
            if (Allows(scope, field.Name)) field.SetValue(result, field.GetValue(data));
        }
        return result;
    }

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    readonly object _lock = new();
    readonly BalanceStudioState _state;
    readonly UniqueBalanceHooks _uniqueHooks;
    readonly IdolBalanceHooks _idolHooks;
    readonly LootBalanceHooks _lootHooks;
    readonly CraftingPoolsEngine _craftingEngine;
    readonly LeagueMechanicsEngine _leaguesEngine;
    readonly MonsterDifficultyEngine _monsterDifficultyEngine;
    readonly CampaignProgressionEngine _campaignEngine;
    readonly Action<string> _log;
    readonly List<StoredPreset> _builtIn;
    List<StoredPreset> _userPresets;

    public PresetManager(
        BalanceStudioState state,
        UniqueBalanceHooks uniqueHooks,
        IdolBalanceHooks idolHooks,
        LootBalanceHooks lootHooks,
        CraftingPoolsEngine craftingEngine,
        LeagueMechanicsEngine leaguesEngine,
        MonsterDifficultyEngine monsterDifficultyEngine,
        CampaignProgressionEngine campaignEngine,
        Action<string> log)
    {
        _state = state;
        _uniqueHooks = uniqueHooks;
        _idolHooks = idolHooks;
        _lootHooks = lootHooks;
        _craftingEngine = craftingEngine;
        _leaguesEngine = leaguesEngine;
        _monsterDifficultyEngine = monsterDifficultyEngine;
        _campaignEngine = campaignEngine;
        _log = log;
        _builtIn = [.. GemBalancePresets.BuildBuiltInGemPresets(), .. BuildBuiltInLootPresets()];
        if (_state.WeakUniquesPreset is { } weakUniques) _builtIn.Add(weakUniques);
        _builtIn.Add(UniqueBalancePresets.BuildVanillaUniquePreset());
        _userPresets = LoadUserPresets();
    }

    public IReadOnlyList<StoredPreset> List(string? scope)
    {
        string? norm = NormalizeScopeOrNull(scope);
        lock (_lock)
        {
            var result = new List<StoredPreset>();
            foreach (var p in _builtIn)
                if (norm is null || p.Scope.Equals(norm, StringComparison.OrdinalIgnoreCase))
                    result.Add(p);
            foreach (var p in _userPresets)
                if (norm is null || p.Scope.Equals(norm, StringComparison.OrdinalIgnoreCase))
                    result.Add(p);
            return result;
        }
    }

    public StoredPreset? Find(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        lock (_lock)
        {
            return _builtIn.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
                ?? _userPresets.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
    }

    public StoredPreset SaveFromCurrent(string scope, string name, string? overwriteId = null, string? description = null)
    {
        string normScope = NormalizeScope(scope);
        string cleanName = string.IsNullOrWhiteSpace(name) ? "Preset" : name.Trim();
        var payload = CapturePayload(normScope, _state.Current);
        return SavePayload(normScope, cleanName, payload, overwriteId, description);
    }

    public StoredPreset SavePayload(string scope, string name, PresetPayload payload, string? overwriteId = null, string? description = null)
    {
        string normScope = NormalizeScope(scope);
        string cleanName = string.IsNullOrWhiteSpace(name) ? "Preset" : name.Trim();
        payload = Project(normScope, payload);
        string now = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm");

        lock (_lock)
        {
            if (!string.IsNullOrWhiteSpace(overwriteId))
            {
                if (BuiltInLeagueProfiles.Find(overwriteId) is not null || _builtIn.Any(p => p.Id.Equals(overwriteId, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Built-in presets cannot be overwritten.");

                int idx = _userPresets.FindIndex(p => p.Id.Equals(overwriteId, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    var updated = _userPresets[idx] with
                    {
                        Scope = normScope,
                        Name = cleanName,
                        Description = description ?? _userPresets[idx].Description,
                        UpdatedAt = now,
                        Data = payload,
                    };
                    var next = new List<StoredPreset>(_userPresets) { [idx] = updated };
                    SaveUserPresetsLocked(next);
                    return updated;
                }
            }

            string id = $"user_{normScope}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Random.Shared.Next(100, 999)}";
            var created = new StoredPreset
            {
                Id = id,
                Scope = normScope,
                Name = cleanName,
                Description = description,
                BuiltIn = false,
                UpdatedAt = now,
                Data = payload,
            };
            SaveUserPresetsLocked(new List<StoredPreset>(_userPresets) { created });
            return created;
        }
    }

    public bool Delete(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        lock (_lock)
        {
            if (BuiltInLeagueProfiles.Find(id) is not null || _builtIn.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                return false;
            var next = new List<StoredPreset>(_userPresets);
            int removed = next.RemoveAll(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) SaveUserPresetsLocked(next);
            return removed > 0;
        }
    }

    public async Task<StoredPreset?> ApplyAsync(string id)
    {
        var preset = Find(id);
        if (preset is null) return null;
        if (preset.Id.Equals(UniqueBalancePresets.BuiltinId, StringComparison.OrdinalIgnoreCase)
            && preset.Data.Uniques is not null)
        {
            _state.RequireTreeBudget(_state.Current.EffectiveTreeMultipliers, _state.Current.Difficulty);
            _state.MergeUniquesPreservingExisting(preset.Data.Uniques);
            _uniqueHooks.SyncAll();
        }
        else
        {
            await ApplyPayloadAsync(preset.Scope, preset.Data).ConfigureAwait(false);
        }
        return preset;
    }

    public async Task ApplyPayloadAsync(string scope, PresetPayload data)
    {
        string norm = NormalizeScope(scope);
        bool syncUniques = false;
        bool syncIdols = false;
        bool syncLoot = false;
        bool syncCrafting = false;
        bool syncLeagues = false;
        bool syncDifficulty = false, syncCampaign = false, syncFast = false;

        data = Project(norm, data);
        if (data.SkipCampaign is { } skip &&
            !SkipCampaignService.ValidateRewards(skip, _uniqueHooks.Catalog, out _, out int row))
            throw new ArgumentException($"skip_reward_invalid #{row}");
        _state.ApplyBatch(candidate =>
        {
            if (data.Trees is not null)
                candidate.SetPassiveTreesConfig(data.Trees);

            // A legacy profile may predate individual sections. Only explicit sections replace state.
            if (norm is "gems" or "all")
            {
                if (data.Gems is not null) candidate.ReplaceAllGems(data.Gems);
                if (data.Awakened is not null) candidate.SetAwakenedConfig(data.Awakened);
            }
            if (data.Uniques is not null)
            {
                candidate.ReplaceAllUniques(data.Uniques);
                syncUniques = true;
            }
            if (data.Idols is not null)
            {
                candidate.SetIdolConfig(data.Idols);
                syncIdols = true;
            }
            if (data.Loot is not null)
            {
                candidate.SetLootConfig(data.Loot);
                syncUniques = true;
                syncLoot = true;
            }
            if (data.Exciting is not null)
                candidate.SetExcitingConfig(data.Exciting);
            if (data.Gamba is not null)
                candidate.SetGambaConfig(data.Gamba);
            if (data.CurrencyExchange is not null)
                candidate.SetCurrencyExchangeConfig(data.CurrencyExchange);
            if (data.Cosmetics is not null)
                candidate.SetCosmeticsConfig(data.Cosmetics);
            if (data.Crafting is not null)
            {
                candidate.SetCraftingConfig(data.Crafting);
                syncCrafting = true;
            }
            if (data.LabEnchantOrb is not null)
                candidate.SetLabEnchantOrbConfig(data.LabEnchantOrb);
            if (data.Leagues is not null)
            {
                candidate.SetLeaguesConfig(data.Leagues);
                syncLeagues = true;
            }
            if (data.Difficulty is not null)
            {
                // Preserve both halves of exports from the old combined editor.
                candidate.SetDifficultyConfig(data.Difficulty);
                syncDifficulty = syncCampaign = true;
            }
            if (data.Monsters is not null)
            {
                candidate.SetDifficultyConfig(new() { Monsters = data.Monsters }, "difficulty");
                syncDifficulty = true;
            }
            if (data.Campaign is not null)
            {
                candidate.SetDifficultyConfig(new() { Campaign = data.Campaign, Paragon = data.Paragon ?? new() }, "campaign");
                syncCampaign = true;
            }
            if (data.SkipCampaign is not null)
                candidate.SetSkipCampaignConfig(data.SkipCampaign);
            if (data.Affliction is not null) candidate.UpdateAffliction(data.Affliction);
            if (data.CadiroFated is not null) candidate.SetCadiroFatedConfig(data.CadiroFated);
            if (data.MirageRestored is not null) candidate.SetMirageRestoredConfig(data.MirageRestored);
            if (data.FastCampaign is not null)
            {
                candidate.UpdateFastCampaign(_ => data.FastCampaign);
                syncFast = true;
            }
            if (data.Qol is not null)
                candidate.SetConvenienceConfig(data.Qol);
            if (data.Challenges is not null)
                candidate.SetChallengesConfig(data.Challenges);
            if (data.Ladder is not null)
                candidate.SetLadderConfig(data.Ladder);
            if (data.ChatHub is not null)
                candidate.SetChatHubConfig(data.ChatHub);
            if (data.DropFeed is not null)
                candidate.SetDropFeedConfig(data.DropFeed);
            if (data.DeathRecap is not null)
                candidate.SetDeathRecapConfig(data.DeathRecap);
            if (data.TreeMultipliers != null) candidate.TrySetTreeMultipliers(data.TreeMultipliers);
            if (data.Automation is not null)
                candidate.SetAutomationConfig(data.Automation);
            if (data.ItemRules is not null) candidate.SetItemRules(data.ItemRules);
            if (data.Targeted is not null) candidate.SetTargeted(data.Targeted);
            if (data.V14 is { Sections.Count: > 0 })
                candidate.MergeV14Sections(data.V14.Sections);

        });

        if (syncUniques && !_uniqueHooks.IsRegistered) _uniqueHooks.SyncAll();
        if (syncIdols && !_idolHooks.IsRegistered) _idolHooks.SyncRanges();
        if (syncLoot && !_lootHooks.IsRegistered) _lootHooks.SyncSourceOverlays();
        if (syncCrafting && !_craftingEngine.IsRegistered) _craftingEngine.SyncAll();
        if (syncLeagues && !_leaguesEngine.IsRegistered) _leaguesEngine.SyncAll();
        if (syncDifficulty && !_monsterDifficultyEngine.IsRegistered) _monsterDifficultyEngine.SyncAll();
        if (syncCampaign && !_campaignEngine.IsRegistered) _campaignEngine.SyncAll();
        if (syncFast && !_campaignEngine.IsRegistered) _campaignEngine.SyncFastCampaign();
        if (syncDifficulty || syncCampaign || syncFast)
            await _campaignEngine.RefreshOnlinePlayersAsync(progression: syncCampaign).ConfigureAwait(false);
    }

    static PresetPayload CapturePayload(string scope, BalanceSnapshot snap) =>
        Project(scope, scope == "difficulty" ? new PresetPayload { Monsters = snap.Difficulty.Monsters, V14 = snap.EffectiveV14 }
            : scope == "campaign" ? new PresetPayload { Campaign = snap.Difficulty.Campaign,
                Paragon = snap.Difficulty.Paragon, Qol = snap.EffectiveConvenience, V14 = snap.EffectiveV14,
                TreeMultipliers = snap.EffectiveTreeMultipliers }
            : new PresetPayload
        {
            Gems = new Dictionary<string, GemOverride>(snap.GemsByEffectId, StringComparer.OrdinalIgnoreCase),
            Awakened = snap.Awakened,
            Uniques = new Dictionary<string, UniqueOverride>(snap.UniquesByKey, StringComparer.OrdinalIgnoreCase),
            Idols = snap.Idols,
            Loot = snap.Loot,
            Exciting = snap.Exciting,
            Gamba = snap.Gamba,
            Cosmetics = snap.Cosmetics,
            Crafting = snap.Crafting,
            Leagues = snap.Leagues,
            Difficulty = snap.Difficulty,
            SkipCampaign = snap.SkipCampaign,
            Affliction = snap.Affliction,
            FastCampaign = snap.FastCampaign,
            Qol = snap.EffectiveConvenience,
            Trees = snap.EffectiveTrees,
            Challenges = snap.Challenges,
            Ladder = snap.Ladder,
            ChatHub = snap.EffectiveChatHub,
            DropFeed = snap.EffectiveDropFeed,
            DeathRecap = snap.EffectiveDeathRecap,
            TreeMultipliers = snap.EffectiveTreeMultipliers,
            Automation = snap.EffectiveAutomation,
            ItemRules = snap.EffectiveItemRules,
            Targeted = snap.EffectiveTargeted,
            CurrencyExchange = snap.EffectiveCurrencyExchange,
            LabEnchantOrb = snap.EffectiveLabEnchantOrb,
            CadiroFated = snap.EffectiveCadiroFated,
            MirageRestored = snap.EffectiveMirageRestored,
            V14 = snap.EffectiveV14,
        });

    static string NormalizeScope(string? scope)
    {
        string s = (scope ?? "").Trim().ToLowerInvariant();
        if (!ValidScopes.Contains(s))
            throw new ArgumentException($"Unsupported preset scope '{scope}'.");
        return s;
    }

    static string? NormalizeScopeOrNull(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope)) return null;
        string s = scope.Trim().ToLowerInvariant();
        return ValidScopes.Contains(s) ? s : null;
    }

    bool _damaged;
    List<StoredPreset> LoadUserPresets()
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<StoredPreset>>(File.ReadAllText(PresetsFilePath), JsonOptions);
            if (list is null) throw new JsonException();
            return list
                .Where(p => p is not null && !p.BuiltIn && !string.IsNullOrWhiteSpace(p.Id) && ValidScopes.Contains(p.Scope))
                .Select(p => p with { BuiltIn = false, Scope = p.Scope.Trim().ToLowerInvariant(), Data = Project(p.Scope.Trim().ToLowerInvariant(), p.Data ?? new PresetPayload()) })
                .ToList();
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
        catch (Exception ex)
        {
            _damaged = true;
            _log($"failed to load {PresetsFilePath}: {ex.Message}");
            return [];
        }
    }

    void SaveUserPresetsLocked(List<StoredPreset> next)
    {
        if (_damaged) throw new BalanceSaveException(new InvalidDataException());
        BalanceJsonFile.Write(PresetsFilePath, next, JsonOptions, _log);
        _userPresets = next;
    }

    static List<StoredPreset> BuildBuiltInLootPresets() =>
    [
        new StoredPreset
        {
            Id = "builtin_loot_vanilla",
            Scope = "loot",
            Name = "Базовый (Ваниль)",
            NameEn = "Vanilla (Default)",
            Description = "Всё по 1.0, бонусы выключены.",
            DescriptionEn = "Everything at 1.0, all bonuses off.",
            BuiltIn = true,
            Data = new PresetPayload { Loot = new LootBalanceConfig() },
        },
        new StoredPreset
        {
            Id = "builtin_loot_soft",
            Scope = "loot",
            Name = "Мягкий",
            NameEn = "Soft",
            Description = "Лёгкий комфорт для соло/малой группы: IIQ/IIR ×1.1, акцент на Rare/Boss/Uber, мягкий буст редкой валюты и T0/T1 уников.",
            DescriptionEn = "Light solo/small-group comfort: IIQ/IIR ×1.1, gentle Rare/Boss/Uber focus, mild rare currency & T0/T1 unique boost.",
            BuiltIn = true,
            Data = new PresetPayload
            {
                Loot = new LootBalanceConfig
                {
                    Global = new GlobalLootMultipliers { Quantity = 1.1, Rarity = 1.1, Gold = 1.1, Maps = 1.0 },
                    MonsterProfiles = new Dictionary<string, MonsterLootProfile>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["rare"] = new() { Quantity = 1.25, Rarity = 1.25, Gold = 1.2, Maps = 1.1, Cards = 1.15, Scarabs = 1.15 },
                        ["unique"] = new() { Quantity = 1.5, Rarity = 1.5, Gold = 1.3, Maps = 1.2, Cards = 1.25, Scarabs = 1.25 },
                        ["map_boss"] = new() { Quantity = 1.5, Rarity = 1.5, Gold = 1.4, Maps = 1.3, Cards = 1.3, Scarabs = 1.3 },
                        ["pinnacle_boss"] = new() { Quantity = 1.8, Rarity = 1.8, Gold = 1.5, Maps = 1.3, Cards = 1.4, Scarabs = 1.4 },
                        ["uber_boss"] = new() { Quantity = 1.8, Rarity = 1.8, Gold = 1.6, Maps = 1.4, Cards = 1.5, Scarabs = 1.5 },
                    },
                    RareAffixScaling = new RareAffixScalingConfig
                    {
                        Enabled = true,
                        MinAffixes = 2, // starting from 3rd affix (count - 2 > 0 => 3+)
                        IiqPerAffix = 0.10,
                        IirPerAffix = 0.15,
                    },
                    Chests = new ChestLootConfig { ChestMultiplier = 1.0, StrongboxMultiplier = 1.3, VaalVesselMultiplier = 1.2 },
                    TierBoosts = new TierBoostConfig
                    {
                        RareCurrency = new(5.0, 1.5),
                        RareCards = new(100.0, 1.0),
                        RareScarabs = new(100.0, 1.0),
                        RareUniques = new(0.02, 1.8),
                    },
                },
            },
        },
        new StoredPreset
        {
            Id = "builtin_loot_medium",
            Scope = "loot",
            Name = "Средний",
            NameEn = "Medium",
            Description = "Бодрый фарм с наградой за сложные бои: акцент на редких, боссов, изгнанников/сущностей и аффиксы.",
            DescriptionEn = "Rewarding farm focused on hard fights: Rare/Boss/Uber multipliers, Rogue Exiles/Essences/Tormented & affix scaling.",
            BuiltIn = true,
            Data = new PresetPayload
            {
                Loot = new LootBalanceConfig
                {
                    Global = new GlobalLootMultipliers { Quantity = 1.0, Rarity = 1.0, Gold = 1.2, Maps = 1.1 },
                    MonsterProfiles = new Dictionary<string, MonsterLootProfile>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["magic"] = new() { Quantity = 1.2, Rarity = 1.2, Gold = 1.15, Maps = 1.1, Cards = 1.15, Scarabs = 1.15 },
                        ["rare"] = new() { Quantity = 1.5, Rarity = 1.5, Gold = 1.4, Maps = 1.25, Cards = 1.35, Scarabs = 1.35 },
                        ["unique"] = new() { Quantity = 1.8, Rarity = 1.8, Gold = 1.5, Maps = 1.3, Cards = 1.4, Scarabs = 1.4 },
                        ["map_boss"] = new() { Quantity = 2.2, Rarity = 2.2, Gold = 1.8, Maps = 1.6, Cards = 1.6, Scarabs = 1.6 },
                        ["pinnacle_boss"] = new() { Quantity = 2.8, Rarity = 2.8, Gold = 2.2, Maps = 1.8, Cards = 2.0, Scarabs = 2.0 },
                        ["uber_boss"] = new() { Quantity = 3.5, Rarity = 3.5, Gold = 2.5, Maps = 2.0, Cards = 2.5, Scarabs = 2.5 },
                        ["rogue_exile"] = new() { Quantity = 1.6, Rarity = 1.6, Gold = 1.5, Maps = 1.2, Cards = 1.4, Scarabs = 1.4 },
                        ["essence"] = new() { Quantity = 1.6, Rarity = 1.6, Gold = 1.4, Maps = 1.2, Cards = 1.4, Scarabs = 1.4 },
                        ["tormented"] = new() { Quantity = 1.6, Rarity = 1.6, Gold = 1.5, Maps = 1.2, Cards = 1.4, Scarabs = 1.4 },
                    },
                    RareAffixScaling = new RareAffixScalingConfig
                    {
                        Enabled = true,
                        MinAffixes = 1, // starting from 2nd affix
                        IiqPerAffix = 0.20,
                        IirPerAffix = 0.30,
                        CardsPerAffix = 0.15,
                        ScarabsPerAffix = 0.15,
                    },
                    Chests = new ChestLootConfig { ChestMultiplier = 1.2, StrongboxMultiplier = 1.6, VaalVesselMultiplier = 1.5 },
                    TierBoosts = new TierBoostConfig
                    {
                        RareCurrency = new(5.0, 2.5),
                        RareCards = new(100.0, 2.0),
                        RareScarabs = new(100.0, 2.0),
                        RareUniques = new(0.02, 3.5),
                    },
                },
            },
        },
        new StoredPreset
        {
            Id = "builtin_loot_strong",
            Scope = "loot",
            Name = "Сильный",
            NameEn = "Strong",
            Description = "Щедрая быстрая лига: высокий дроп с редких, боссов и уберов, сильный буст редкой валюты, карт, скарабов и T0/T1 уников.",
            DescriptionEn = "Generous fast league: high Rare/Boss/Uber scaling, strong affix bonuses, boosted rare currency, cards, scarabs & T0/T1 uniques.",
            BuiltIn = true,
            Data = new PresetPayload
            {
                Loot = new LootBalanceConfig
                {
                    Global = new GlobalLootMultipliers { Quantity = 1.3, Rarity = 1.5, Gold = 1.5, Maps = 1.3 },
                    MonsterProfiles = new Dictionary<string, MonsterLootProfile>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["magic"] = new() { Quantity = 1.3, Rarity = 1.3, Gold = 1.25, Maps = 1.15, Cards = 1.25, Scarabs = 1.25 },
                        ["rare"] = new() { Quantity = 2.0, Rarity = 2.0, Gold = 1.8, Maps = 1.5, Cards = 1.8, Scarabs = 1.8 },
                        ["unique"] = new() { Quantity = 2.5, Rarity = 2.5, Gold = 2.0, Maps = 1.6, Cards = 2.0, Scarabs = 2.0 },
                        ["map_boss"] = new() { Quantity = 3.5, Rarity = 3.5, Gold = 2.5, Maps = 2.2, Cards = 2.5, Scarabs = 2.5 },
                        ["pinnacle_boss"] = new() { Quantity = 4.5, Rarity = 4.5, Gold = 3.0, Maps = 2.5, Cards = 3.0, Scarabs = 3.0 },
                        ["uber_boss"] = new() { Quantity = 6.0, Rarity = 6.0, Gold = 4.0, Maps = 3.0, Cards = 4.0, Scarabs = 4.0 },
                        ["rogue_exile"] = new() { Quantity = 2.0, Rarity = 2.0, Gold = 1.8, Maps = 1.4, Cards = 1.8, Scarabs = 1.8 },
                        ["essence"] = new() { Quantity = 2.0, Rarity = 2.0, Gold = 1.6, Maps = 1.4, Cards = 1.8, Scarabs = 1.8 },
                        ["tormented"] = new() { Quantity = 2.0, Rarity = 2.0, Gold = 1.8, Maps = 1.4, Cards = 1.8, Scarabs = 1.8 },
                        ["league"] = new() { Quantity = 1.5, Rarity = 1.5, Gold = 1.4, Maps = 1.2, Cards = 1.5, Scarabs = 1.5 },
                    },
                    RareAffixScaling = new RareAffixScalingConfig
                    {
                        Enabled = true,
                        MinAffixes = 0, // starting from 1st affix
                        IiqPerAffix = 0.35,
                        IirPerAffix = 0.50,
                        GoldPerAffix = 0.25,
                        CardsPerAffix = 0.25,
                        ScarabsPerAffix = 0.25,
                    },
                    Chests = new ChestLootConfig { ChestMultiplier = 1.5, StrongboxMultiplier = 2.2, VaalVesselMultiplier = 2.0 },
                    TierBoosts = new TierBoostConfig
                    {
                        RareCurrency = new(5.0, 5.0),
                        RareCards = new(100.0, 3.5),
                        RareScarabs = new(100.0, 3.5),
                        RareUniques = new(0.02, 7.0),
                    },
                },
            },
        },
    ];
}
