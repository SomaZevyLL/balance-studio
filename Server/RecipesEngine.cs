using System.Collections.Immutable;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record RecipeBaseMetaDto(string Id, string Name, int MaxStack);

public sealed record RecipeQuoteItemDto(string Base, string Name, int Count);

public sealed record RecipeQuoteRewardDto(string Id, string Base, string Name, int Count);

public sealed record RecipePreviewOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    RecipeQuoteItemDto[] Used,
    RecipeQuoteRewardDto[] Rewards,
    RecipeQuoteItemDto[] Left);

/// <summary>
/// V14-35 Vendor recipes engine (F-profile section <c>"recipes"</c>):
/// - Subscribes to <c>GameEvents.VendorRecipe</c> strictly when enabled with valid leagues and rules;
/// - Enforces <c>ctx.Player.Character.Ssf</c> and exact league ID match (never detects SSF by substring);
/// - Shares the exact stack-aggregation and one-shot-per-rule algorithm between live trades and preview;
/// - Leaves unconsumed remainders untouched for standard vendor sale;
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class RecipesEngine : IDisposable
{
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    IDisposable? _recipeSubscription;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _activeFlag;
    int _disposed;

    ActiveRecipePlan? _activePlan;

    internal Func<IReadOnlyList<string>>? AvailableLeaguesProvider { get; set; }
    internal Func<IEnumerable<(string FromBase, string ToBase)>>? ExternalEdgesProvider { get; set; }
    internal Action? BeforeCommitHook { get; set; }

    /// <summary>Directed edges of currently active SSF vendor recipes for symmetric cross-cycle checks (e.g. V14-42).</summary>
    internal IEnumerable<(string FromBase, string ToBase)> GetActiveDirectedEdges()
    {
        var plan = Volatile.Read(ref _activePlan);
        if (plan is null || plan.Rules.IsEmpty)
            return [];
        var edges = new List<(string FromBase, string ToBase)>(plan.Rules.Length * 2);
        for (int i = 0; i < plan.Rules.Length; i++)
        {
            var r = plan.Rules[i];
            for (int j = 0; j < r.Inputs.Length; j++)
                edges.Add((r.Inputs[j].Base, r.Output.Base));
        }
        return edges;
    }

    public RecipesEngine(Action<string> log)
    {
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation hot-path check when disabled.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    internal bool IsSubscribed
    {
        get
        {
            lock (_gate)
                return _recipeSubscription is not null;
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecipesEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _ownerId = v14Engine.OwnerId;
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachRecipes(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = RecipesConfig.SectionSlug,
        ParentTab = "gamba",
        PresetScope = "gamba",
        TargetKey = "v1435",
        TitleRu = "Рецепты торговцев",
        TitleEn = "Vendor recipes",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Recipes",
        DefaultConfig = static () => RecipesConfig.DefaultJsonElement,
        Validate = ValidateSection,
        IsActive = static el => RecipesConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, ru: true),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildRecipesMetaFromContext(ctx, snap, this),
        DescribeChange = static el => RecipesConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => RecipesConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    public V14ValidationResult ValidateSection(JsonElement raw, bool strict)
    {
        var catalog = TryGetProgramItems();
        if (!RecipesConfig.TryParse(raw, strict, catalog, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid vendor recipes configuration.");

        if (strict && cfg.Rules.Length > 0)
        {
            var extra = ExternalEdgesProvider?.Invoke();
            if (extra is not null)
            {
                var combinedErr = RecipesConfig.ValidateCombinedGraph(cfg.Rules, extra);
                if (combinedErr is not null)
                    return V14ValidationResult.Fail(combinedErr.Value.Status, combinedErr.Value.Code, combinedErr.Value.Message);
            }
        }

        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecipesEngine));
        var catalog = TryGetProgramItems();
        if (!RecipesConfig.TryParse(config, strict: true, catalog, out var cfg, out int status, out _, out string? err))
        {
            if (status == 409) throw new InvalidOperationException(err ?? "Recipe conflict.");
            throw new ArgumentException(err ?? "Invalid vendor recipes configuration.");
        }

        if (!cfg.HasActiveEffect)
            return new PreparedPlan(cfg, null);

        var extra = ExternalEdgesProvider?.Invoke();
        if (extra is not null)
        {
            var combinedErr = RecipesConfig.ValidateCombinedGraph(cfg.Rules, extra);
            if (combinedErr is not null)
            {
                if (combinedErr.Value.Status == 409)
                    throw new InvalidOperationException(combinedErr.Value.Message);
                throw new ArgumentException(combinedErr.Value.Message);
            }
        }

        var plan = CompilePlan(cfg, catalog);
        return new PreparedPlan(cfg, plan);
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecipesEngine));
        var p = prepared as PreparedPlan ?? new PreparedPlan(RecipesConfig.Default, null);

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(RecipesEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            var prevPlan = _activePlan;
            bool prevActive = _activeFlag != 0;

            try
            {
                BeforeCommitHook?.Invoke();
                if (p.ActivePlan is not null)
                {
                    Volatile.Write(ref _activePlan, p.ActivePlan);
                    Volatile.Write(ref _activeFlag, 1);
                    if (_recipeSubscription is null)
                        _recipeSubscription = GameEvents.VendorRecipe.Add(_ownerId, OnVendorRecipe);
                }
                else
                {
                    Volatile.Write(ref _activePlan, null);
                    Volatile.Write(ref _activeFlag, 0);
                    DisposeSubscriptionLocked();
                }
            }
            catch
            {
                Volatile.Write(ref _activePlan, prevPlan);
                Volatile.Write(ref _activeFlag, prevActive ? 1 : 0);
                if (prevPlan is not null && _recipeSubscription is null)
                {
                    try { _recipeSubscription = GameEvents.VendorRecipe.Add(_ownerId, OnVendorRecipe); }
                    catch (Exception rbEx) { _log($"[v14-recipes] rollback resubscribe failed: {rbEx.Message}"); }
                }
                else if (prevPlan is null)
                {
                    DisposeSubscriptionLocked();
                }
                throw;
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen) return;
            Volatile.Write(ref _activePlan, null);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
        }
    }

    void DisposeSubscriptionLocked()
    {
        var sub = Interlocked.Exchange(ref _recipeSubscription, null);
        if (sub is null) return;
        try { sub.Dispose(); }
        catch (Exception ex) { _log($"[v14-recipes] unsubscribe failed: {ex.Message}"); }
    }

    static ActiveRecipePlan CompilePlan(RecipesConfig cfg, ItemCatalog? catalog)
    {
        var leagueSet = cfg.Leagues.ToImmutableHashSet(StringComparer.Ordinal);
        var compiledRules = ImmutableArray.CreateBuilder<CompiledRule>(cfg.Rules.Length);
        foreach (var r in cfg.Rules)
        {
            var inputs = ImmutableArray.CreateBuilder<CompiledIngredient>(r.Inputs.Length);
            foreach (var inp in r.Inputs)
                inputs.Add(new CompiledIngredient(inp.Base, ResolveHash(catalog, inp.Base), inp.Count));
            compiledRules.Add(new CompiledRule(
                r.Id,
                inputs.ToImmutable(),
                new CompiledIngredient(r.Output.Base, ResolveHash(catalog, r.Output.Base), r.Output.Count)));
        }
        return new ActiveRecipePlan(leagueSet, compiledRules.ToImmutable());
    }

    void OnVendorRecipe(VendorRecipeContext ctx)
    {
        if (Volatile.Read(ref _activeFlag) == 0)
            return;
        var plan = Volatile.Read(ref _activePlan);
        if (plan is null || ctx.Player is null)
            return;
        if (!ctx.Player.Character.Ssf)
            return;

        string? leagueId;
        try { leagueId = Program.LeagueFor(ctx.Player)?.Id; }
        catch { return; }
        if (string.IsNullOrEmpty(leagueId) || !plan.Leagues.Contains(leagueId))
            return;

        ApplyCompiledRules(ctx, plan.Rules);
    }

    /// <summary>Executes compiled rules directly on a <see cref="VendorRecipeContext"/> (used by live hook and isolated checks).</summary>
    internal static void ApplyCompiledRules(VendorRecipeContext ctx, IReadOnlyList<CompiledRule> rules)
    {
        var offered = ctx.Offered;
        if (offered.Count == 0 || rules.Count == 0) return;

        // Order offered stacks strictly by ascending item Id.
        var ordered = new List<InventoryItem>(offered.Count);
        for (int i = 0; i < offered.Count; i++)
            ordered.Add(offered[i]);
        ordered.Sort(static (a, b) => a.Id.CompareTo(b.Id));

        for (int rIdx = 0; rIdx < rules.Count; rIdx++)
        {
            var rule = rules[rIdx];
            var outType = ctx.Catalog.ById(rule.Output.Base);
            if (outType is not { Supported: true } || IsRetiredSafe(outType.Id))
                continue;
            if (rule.Output.Count < 1 || rule.Output.Count > outType.MaxStack)
                continue;

            var consumePlan = BuildConsumptionPlan(ordered, rule.Inputs, ctx.Remaining);
            if (consumePlan is null)
                continue;

            var reward = ItemCatalog.Create(outType, random: ctx.Random) with { StackSize = (ushort)rule.Output.Count };
            if (ctx.TryConsumeAll(consumePlan))
                ctx.AddReward(reward, rule.Id);
        }
    }

    static List<(uint ItemId, int Count)>? BuildConsumptionPlan(
        IReadOnlyList<InventoryItem> ordered,
        IReadOnlyList<CompiledIngredient> inputs,
        Func<uint, int> remainingOf)
    {
        var plan = new List<(uint ItemId, int Count)>();
        for (int i = 0; i < inputs.Count; i++)
        {
            var ing = inputs[i];
            int needed = ing.Count;
            if (ing.Hash == 0 || needed <= 0) return null;

            for (int j = 0; j < ordered.Count && needed > 0; j++)
            {
                var inv = ordered[j];
                if (inv.Item.TypeHash != ing.Hash) continue;
                int avail = remainingOf(inv.Id);
                if (avail <= 0) continue;
                int take = Math.Min(avail, needed);
                plan.Add((inv.Id, take));
                needed -= take;
            }

            if (needed > 0) return null;
        }
        return plan.Count > 0 ? plan : null;
    }

    /// <summary>
    /// Shared non-mutating dry-run quote for <c>POST /api/v14/recipes/preview</c>.
    /// Performs zero writes to world state, RNG, or revisions.
    /// </summary>
    public RecipePreviewOutcome Preview(JsonElement rawConfig, IReadOnlyList<RecipeIngredientConfig> offered, ItemCatalog? catalogOverride = null)
    {
        var catalog = catalogOverride ?? TryGetProgramItems();
        if (!RecipesConfig.TryParse(rawConfig, strict: true, catalog, out var cfg, out int status, out string? code, out string? err))
            return new RecipePreviewOutcome(false, status, code, err, [], [], []);

        var extra = ExternalEdgesProvider?.Invoke();
        if (extra is not null)
        {
            var combinedErr = RecipesConfig.ValidateCombinedGraph(cfg.Rules, extra);
            if (combinedErr is not null)
                return new RecipePreviewOutcome(false, combinedErr.Value.Status, combinedErr.Value.Code, combinedErr.Value.Message, [], [], []);
        }

        // Build synthetic stacks ordered by ascending synthetic Id.
        var stacks = new List<(uint Id, string Base, uint Hash, int Initial, int Remaining)>(offered.Count);
        uint nextId = 1;
        for (int i = 0; i < offered.Count; i++)
        {
            var entry = offered[i];
            if (!RecipesConfig.IsAllowedBaseId(entry.Base) || IsRetiredSafe(entry.Base))
                return new RecipePreviewOutcome(false, 422, "range", $"Currency base '{entry.Base}' is not allowed or retired.", [], [], []);
            if (entry.Count < 1 || entry.Count > 10_000)
                return new RecipePreviewOutcome(false, 422, "range", "Offered count must be between 1 and 10000.", [], [], []);
            if (catalog is not null && catalog.ById(entry.Base) is not { Supported: true })
                return new RecipePreviewOutcome(false, 422, "range", $"Currency base '{entry.Base}' is missing or unsupported.", [], [], []);
            stacks.Add((nextId++, entry.Base, ResolveHash(catalog, entry.Base), entry.Count, entry.Count));
        }

        var remById = new Dictionary<uint, int>(stacks.Count);
        foreach (var s in stacks)
            remById[s.Id] = s.Remaining;

        var usedAgg = new Dictionary<string, int>(StringComparer.Ordinal);
        var rewardsList = new List<RecipeQuoteRewardDto>();

        var compiled = CompilePlan(cfg, catalog).Rules;
        for (int rIdx = 0; rIdx < compiled.Length; rIdx++)
        {
            var rule = compiled[rIdx];
            if (catalog is not null)
            {
                var outType = catalog.ById(rule.Output.Base);
                if (outType is not { Supported: true } || IsRetiredSafe(outType.Id) || rule.Output.Count > outType.MaxStack)
                    continue;
            }

            var plan = new List<(int StackIdx, string Base, int Count)>();
            bool canMatch = true;
            for (int i = 0; i < rule.Inputs.Length; i++)
            {
                var inp = rule.Inputs[i];
                int needed = inp.Count;
                for (int sIdx = 0; sIdx < stacks.Count && needed > 0; sIdx++)
                {
                    var st = stacks[sIdx];
                    if (st.Hash != inp.Hash) continue;
                    int avail = remById[st.Id];
                    if (avail <= 0) continue;
                    int take = Math.Min(avail, needed);
                    plan.Add((sIdx, st.Base, take));
                    needed -= take;
                }
                if (needed > 0)
                {
                    canMatch = false;
                    break;
                }
            }

            if (!canMatch || plan.Count == 0)
                continue;

            // Atomically deduct from synthetic stacks.
            foreach (var (sIdx, baseId, take) in plan)
            {
                uint sid = stacks[sIdx].Id;
                remById[sid] -= take;
                usedAgg[baseId] = usedAgg.GetValueOrDefault(baseId) + take;
            }

            rewardsList.Add(new RecipeQuoteRewardDto(
                rule.Id,
                rule.Output.Base,
                DisplayNameOf(catalog, rule.Output.Base),
                rule.Output.Count));
        }

        var leftAgg = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var s in stacks)
        {
            int left = remById[s.Id];
            if (left > 0)
                leftAgg[s.Base] = leftAgg.GetValueOrDefault(s.Base) + left;
        }

        var usedDtos = usedAgg
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new RecipeQuoteItemDto(kv.Key, DisplayNameOf(catalog, kv.Key), kv.Value))
            .ToArray();
        var leftDtos = leftAgg
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new RecipeQuoteItemDto(kv.Key, DisplayNameOf(catalog, kv.Key), kv.Value))
            .ToArray();

        return new RecipePreviewOutcome(true, 200, null, null, usedDtos, [.. rewardsList], leftDtos);
    }

    public object BuildMeta(BalanceSnapshot snapshot, bool ru)
    {
        _ = snapshot;
        _ = ru;
        var catalog = TryGetProgramItems();
        var bases = new List<RecipeBaseMetaDto>(RecipesConfig.AllowedCurrencyIds.Length);
        foreach (string id in RecipesConfig.AllowedCurrencyIds)
        {
            if (IsRetiredSafe(id)) continue;
            var bt = catalog?.ById(id);
            if (catalog is not null && bt is not { Supported: true }) continue;
            int maxStack = bt is not null ? Math.Max(1, (int)bt.MaxStack) : RecipesConfig.MaxOutputCountFallback;
            string name = bt is not null && !string.IsNullOrWhiteSpace(bt.Name) ? bt.Name : FallbackBaseName(id);
            bases.Add(new RecipeBaseMetaDto(id, name, maxStack));
        }

        return new
        {
            Bases = bases,
            Leagues = GetAvailableLeagues(),
            MaxRules = RecipesConfig.MaxRules,
            MaxInputs = RecipesConfig.MaxInputsPerRule,
            MaxInputCount = RecipesConfig.MaxInputCount,
        };
    }

    IReadOnlyList<string> GetAvailableLeagues()
    {
        if (AvailableLeaguesProvider is { } custom)
            return NormalizeLeagues(custom());

        var found = new List<string>();
        try
        {
            if (Directory.Exists("Leagues"))
            {
                foreach (string dir in Directory.GetDirectories("Leagues"))
                {
                    string name = Path.GetFileName(dir);
                    if (!string.IsNullOrWhiteSpace(name) && !name.StartsWith('.') && !name.StartsWith('_'))
                        found.Add(name);
                }
            }
        }
        catch { }

        return NormalizeLeagues(found);
    }

    static IReadOnlyList<string> NormalizeLeagues(IEnumerable<string>? source)
    {
        if (source is null) return [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();
        foreach (string raw in source)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string clean = raw.Trim();
            if (clean.Length > RecipesConfig.MaxLeagueIdLength) continue;
            if (seen.Add(clean))
                list.Add(clean);
        }
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    static string DisplayNameOf(ItemCatalog? catalog, string id)
    {
        var bt = catalog?.ById(id);
        return bt is not null && !string.IsNullOrWhiteSpace(bt.Name) ? bt.Name : FallbackBaseName(id);
    }

    static string FallbackBaseName(string id) => id switch
    {
        "Metadata/Items/Currency/CurrencyIdentification" => "Scroll of Wisdom",
        "Metadata/Items/Currency/CurrencyUpgradeToMagic" => "Orb of Transmutation",
        "Metadata/Items/Currency/CurrencyRerollMagic" => "Orb of Alteration",
        "Metadata/Items/Currency/CurrencyUpgradeRandomly" => "Orb of Chance",
        "Metadata/Items/Currency/CurrencyUpgradeToRare" => "Orb of Alchemy",
        "Metadata/Items/Currency/CurrencyRerollRare" => "Chaos Orb",
        "Metadata/Items/Currency/CurrencyModValues" => "Divine Orb",
        _ => "Currency",
    };

    static uint ResolveHash(ItemCatalog? catalog, string id)
    {
        if (catalog?.ById(id) is { Supported: true } bt)
            return bt.Hash;
        try { return ItemCatalog.ComputeHash32(id); }
        catch { return 0; }
    }

    static ItemCatalog? TryGetProgramItems()
    {
        try { return Program.Items; }
        catch { return null; }
    }

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IDisposable? reg;
        V14Engine? v14;
        lock (_gate)
        {
            Volatile.Write(ref _activePlan, null);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
            reg = _v14Registration;
            _v14Registration = null;
            v14 = _attachedV14;
            _attachedV14 = null;
        }
        v14?.DetachRecipes(this);
        try { reg?.Dispose(); }
        catch { }
    }

    internal sealed record CompiledIngredient(string Base, uint Hash, int Count);

    internal sealed record CompiledRule(
        string Id,
        ImmutableArray<CompiledIngredient> Inputs,
        CompiledIngredient Output);

    sealed record ActiveRecipePlan(
        ImmutableHashSet<string> Leagues,
        ImmutableArray<CompiledRule> Rules);

    sealed record PreparedPlan(RecipesConfig Config, ActiveRecipePlan? ActivePlan);

    sealed class ActivationHandle(RecipesEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
