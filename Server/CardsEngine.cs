using System.Collections.Immutable;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record CardAreaLinkDto(string Id, int MinTier, string? Name = null);

public sealed record CardCatalogEntry(
    string Id,
    string Name,
    int Stack,
    string Kind,
    string Reward,
    int Count,
    ImmutableArray<CardAreaLinkDto> Areas);

public sealed record CardsCatalogSnapshot(
    ImmutableArray<CardCatalogEntry> Entries,
    ImmutableDictionary<string, CardCatalogEntry> ById,
    ImmutableHashSet<string> KnownAreas,
    int RawRewardRows,
    int RawAreaLinkRows,
    int UnmatchedLinks,
    int AmbiguousNames,
    int DisabledExcluded,
    int RetiredExcluded,
    bool Available);

/// <summary>
/// V14-42 Divination cards runtime engine (F-profile section <c>"cards"</c>).
/// Reads <c>divination_card_rewards</c> and <c>drop_card_areas</c> via reflection on
/// <c>GameData.Store.LoadRows</c> (no compile-time dependency on <c>GameServer.Storage</c>),
/// filters <c>!ItemDrops.IsRetired</c>, checks symmetric cross-cycles with <see cref="RecipesEngine"/>,
/// rolls additive area drops strictly on exact 3-way ordinal area match (never AreaTags),
/// and provides full-stack bonus vendor exchange rules without touching native set turn-ins.
/// </summary>
public sealed class CardsEngine : IDisposable
{
    readonly Action<string> _log;
    readonly Func<CardsCatalogSnapshot>? _catalogOverride;
    readonly Func<MapDevice?> _mapDeviceProvider;
    readonly Func<ItemCatalog?> _itemsProvider;
    readonly Func<string, bool> _isRetired;
    readonly object _gate = new();

    ActiveCardsPlan? _activePlan;
    IDisposable? _dropsSub;
    IDisposable? _recipeSub;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _cachedRev = -1;
    CardsCatalogSnapshot? _cachedCatalog;
    int _disposed;

    internal Func<IEnumerable<(string FromBase, string ToBase)>>? ExternalRecipeEdgesProvider { get; set; }

    public CardsEngine(
        Action<string> log,
        Func<CardsCatalogSnapshot>? catalogOverride = null,
        Func<MapDevice?>? mapDeviceProvider = null,
        Func<ItemCatalog?>? itemsProvider = null,
        Func<string, bool>? isRetired = null)
    {
        _log = log;
        _catalogOverride = catalogOverride;
        _mapDeviceProvider = mapDeviceProvider ?? (static () => Game.MapDevices);
        _itemsProvider = itemsProvider ?? TryGetProgramItems;
        _isRetired = isRetired ?? IsRetiredSafe;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activePlan) is not null;
    public bool HasDropSubscription => Volatile.Read(ref _dropsSub) is not null;
    public bool HasRecipeSubscription => Volatile.Read(ref _recipeSub) is not null;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(CardsEngine));
        _ownerId = v14Engine.OwnerId;
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachCards(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = CardsConfig.SectionSlug,
        ParentTab = "loot",
        PresetScope = "loot",
        TargetKey = "v1442",
        TitleRu = "Карточки гадания",
        TitleEn = "Divination cards",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Cards",
        DefaultConfig = static () => CardsConfig.DefaultJsonElement,
        Validate = ValidateSection,
        IsActive = static el => CardsConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildCardsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => CardsConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => CardsConfig.TryParse(el, strict: false, catalog: null, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    public CardsCatalogSnapshot GetCatalog()
    {
        int rev = GameData.Current.Revision;
        lock (_gate)
        {
            if (_cachedCatalog is not null && _cachedRev == rev)
                return _cachedCatalog;
            var built = _catalogOverride is not null
                ? _catalogOverride()
                : LoadCatalogFromStore(_itemsProvider(), _isRetired);
            _cachedCatalog = built;
            _cachedRev = rev;
            return built;
        }
    }

    internal IEnumerable<(string FromBase, string ToBase)> GetActiveRecipeEdges()
    {
        var plan = Volatile.Read(ref _activePlan);
        if (plan is null || plan.Exchanges.IsEmpty)
            return [];
        var list = new List<(string FromBase, string ToBase)>(plan.Exchanges.Length);
        for (int i = 0; i < plan.Exchanges.Length; i++)
        {
            var ex = plan.Exchanges[i];
            list.Add((ex.CardId, ex.RewardBase));
        }
        return list;
    }

    V14ValidationResult ValidateSection(JsonElement raw, bool strict)
    {
        var items = _itemsProvider();
        if (!CardsConfig.TryParse(raw, strict, items, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid divination cards configuration.");

        if (strict && cfg.Rules.Length > 0)
        {
            var cat = GetCatalog();
            var ruleErr = ValidateRulesAgainstCatalogAndRecipes(cfg.Rules, cat, items);
            if (ruleErr is not null)
                return V14ValidationResult.Fail(ruleErr.Value.Status, ruleErr.Value.Code, ruleErr.Value.Message);
        }

        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    (int Status, string Code, string Message)? ValidateRulesAgainstCatalogAndRecipes(
        IReadOnlyList<CardRuleConfig> rules,
        CardsCatalogSnapshot cat,
        ItemCatalog? items)
    {
        var extraEdges = new List<(string FromBase, string ToBase)>();
        foreach (var r in rules)
        {
            if (_isRetired(r.CardId))
                return (422, "range", "Retired divination card cannot be configured.");
            if (cat.Available && !cat.ById.ContainsKey(r.CardId))
                return (422, "range", $"Divination card '{r.CardId}' is missing, disabled, or ambiguous.");
            if (cat.Available && items is not null && items.ById(r.CardId) is not { Supported: true })
                return (422, "range", $"Divination card '{r.CardId}' is unsupported.");
            if (r.RewardBase is not null)
            {
                if (!RecipesConfig.IsAllowedBaseId(r.RewardBase) || _isRetired(r.RewardBase))
                    return (422, "range", $"Reward base '{r.RewardBase}' is not allowed or retired.");
                extraEdges.Add((r.CardId, r.RewardBase));
            }
        }

        if (extraEdges.Count > 0)
        {
            var external = ExternalRecipeEdgesProvider?.Invoke();
            if (external is not null)
                extraEdges.AddRange(external);
            var cycleErr = RecipesConfig.ValidateCombinedGraph(Array.Empty<RecipeRuleConfig>(), extraEdges);
            if (cycleErr is not null)
                return cycleErr;
        }
        return null;
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        _ = ownerId;
        if (IsDisposed) throw new ObjectDisposedException(nameof(CardsEngine));
        var items = _itemsProvider();
        if (!CardsConfig.TryParse(config, strict: true, items, out var cfg, out int status, out _, out string? err))
        {
            if (status == 409) throw new InvalidOperationException(err ?? "Divination card conflict.");
            throw new ArgumentException(err ?? "Invalid divination cards configuration.");
        }

        if (!cfg.HasActiveEffect)
            return new PreparedCards(cfg, null);

        var cat = GetCatalog();
        var ruleErr = ValidateRulesAgainstCatalogAndRecipes(cfg.Rules, cat, items);
        if (ruleErr is not null)
        {
            if (ruleErr.Value.Status == 409)
                throw new InvalidOperationException(ruleErr.Value.Message);
            throw new ArgumentException(ruleErr.Value.Message);
        }

        var dropsByArea = new Dictionary<string, List<CompiledDropRule>>(StringComparer.Ordinal);
        var exchangeMap = new Dictionary<string, CompiledExchangeRule>(StringComparer.Ordinal);

        for (int i = 0; i < cfg.Rules.Length; i++)
        {
            var r = cfg.Rules[i];
            if (r.ChanceBps > 0)
            {
                if (!dropsByArea.TryGetValue(r.AreaId, out var list))
                    dropsByArea[r.AreaId] = list = [];
                list.Add(new CompiledDropRule(r.CardId, r.AreaId, r.MinTier, r.ChanceBps));
            }

            if (r.RewardBase is not null && !exchangeMap.ContainsKey(r.CardId))
            {
                int stackSize = cat.ById.TryGetValue(r.CardId, out var meta) ? Math.Max(1, meta.Stack) : 1;
                uint cardHash = ResolveHash(items, r.CardId);
                exchangeMap[r.CardId] = new CompiledExchangeRule(r.CardId, cardHash, stackSize, r.RewardBase, r.Count);
            }
        }

        var immDrops = dropsByArea.ToImmutableDictionary(
            static kv => kv.Key,
            static kv => kv.Value.ToImmutableArray(),
            StringComparer.Ordinal);
        var immEx = exchangeMap.Values.OrderBy(static e => e.CardId, StringComparer.Ordinal).ToImmutableArray();
        return new PreparedCards(cfg, new ActiveCardsPlan(immDrops, immEx));
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(CardsEngine));
        var p = prepared as PreparedCards ?? new PreparedCards(CardsConfig.Default, null);

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(CardsEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            if (p.Plan is not null)
            {
                Volatile.Write(ref _activePlan, p.Plan);
                if (!p.Plan.DropsByArea.IsEmpty)
                    _dropsSub ??= GameEvents.Drops.Add(_ownerId, OnDrops);
                else
                    DisposeOne(ref _dropsSub);

                if (!p.Plan.Exchanges.IsEmpty)
                    _recipeSub ??= GameEvents.VendorRecipe.Add(_ownerId, OnVendorRecipe);
                else
                    DisposeOne(ref _recipeSub);
            }
            else
            {
                Volatile.Write(ref _activePlan, null);
                DisposeOne(ref _dropsSub);
                DisposeOne(ref _recipeSub);
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    static void DisposeOne(ref IDisposable? sub)
    {
        var taken = Interlocked.Exchange(ref sub, null);
        if (taken is null) return;
        try { taken.Dispose(); } catch { }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen) return;
            Volatile.Write(ref _activePlan, null);
            DisposeOne(ref _dropsSub);
            DisposeOne(ref _recipeSub);
        }
    }

    void OnDrops(DropRoll roll)
    {
        var plan = Volatile.Read(ref _activePlan);
        if (plan is null || plan.DropsByArea.IsEmpty)
            return;
        var player = roll.Player;
        if (player is null) return;
        string? playerLeague = null;
        try { playerLeague = Program.LeagueFor(player)?.Id; }
        catch { }
        ApplyDrops(plan.DropsByArea, roll, player.Layout?.Id, Game.MapRunOf(player), playerLeague, () => Game.AreaRng(player));
    }

    internal void ApplyDrops(
        ImmutableDictionary<string, ImmutableArray<CompiledDropRule>> dropsByArea,
        DropRoll roll,
        string? layoutId,
        MapDevice.Run? run,
        string? playerLeague,
        Func<Random> rngProvider)
    {
        if (roll.Cancel) return;
        if (roll.Context is not { } ctx || string.IsNullOrEmpty(ctx.AreaId))
            return;
        if (string.IsNullOrEmpty(layoutId) || run is null || !run.Atlas || !run.Area.UsesAtlas || run.Area.IsUniqueMapArea)
            return;

        // Strict 3-way ordinal match — never falls back to AreaTags.
        string areaId = ctx.AreaId;
        if (!string.Equals(areaId, layoutId, StringComparison.Ordinal)
            || !string.Equals(layoutId, run.Area.Id, StringComparison.Ordinal))
            return;

        if (!string.IsNullOrEmpty(ctx.LeagueId) && !string.IsNullOrEmpty(playerLeague)
            && !string.Equals(ctx.LeagueId, playerLeague, StringComparison.OrdinalIgnoreCase))
            return;

        if (!dropsByArea.TryGetValue(areaId, out var rules) || rules.IsEmpty)
            return;

        int tier = run.Area.Tier;
        Random? rng = null;
        for (int i = 0; i < rules.Length; i++)
        {
            var r = rules[i];
            if (tier < r.MinTier) continue;
            if (r.ChanceBps <= 0) continue; // Zero chance never touches RNG.
            if (_isRetired(r.CardId)) continue;
            rng ??= rngProvider();
            if (rng.Next(10000) < r.ChanceBps)
                roll.Items.Add(r.CardId);
        }
    }

    void OnVendorRecipe(VendorRecipeContext ctx)
    {
        var plan = Volatile.Read(ref _activePlan);
        if (plan is null || plan.Exchanges.IsEmpty)
            return;
        ApplyExchanges(plan.Exchanges, ctx);
    }

    internal void ApplyExchanges(IReadOnlyList<CompiledExchangeRule> exchanges, VendorRecipeContext ctx)
    {
        var offered = ctx.Offered;
        if (offered.Count == 0 || exchanges.Count == 0)
            return;

        var ordered = new List<InventoryItem>(offered.Count);
        for (int i = 0; i < offered.Count; i++)
            ordered.Add(offered[i]);
        ordered.Sort(static (a, b) => a.Id.CompareTo(b.Id));

        for (int i = 0; i < exchanges.Count; i++)
        {
            var ex = exchanges[i];
            if (ex.CardHash == 0 || ex.StackSize < 1) continue;
            if (_isRetired(ex.CardId) || _isRetired(ex.RewardBase)) continue;
            if (!RecipesConfig.IsAllowedBaseId(ex.RewardBase)) continue;
            var outType = ctx.Catalog.ById(ex.RewardBase);
            if (outType is not { Supported: true }) continue;
            if (ex.Count < 1 || ex.Count > outType.MaxStack) continue;

            // Require the exact FULL native stack size (e.g. 11/12 consumes nothing).
            int needed = ex.StackSize;
            var consumePlan = new List<(uint ItemId, int Count)>();
            for (int j = 0; j < ordered.Count && needed > 0; j++)
            {
                var inv = ordered[j];
                if (inv.Item.TypeHash != ex.CardHash) continue;
                int avail = ctx.Remaining(inv.Id);
                if (avail <= 0) continue;
                int take = Math.Min(avail, needed);
                consumePlan.Add((inv.Id, take));
                needed -= take;
            }

            if (needed > 0 || consumePlan.Count == 0)
                continue;

            var reward = ItemCatalog.Create(outType, random: ctx.Random) with { StackSize = (ushort)ex.Count };
            if (ctx.TryConsumeAll(consumePlan))
                ctx.AddReward(reward, $"v14card-{ex.CardHash}");
        }
    }

    public static CardsCatalogSnapshot LoadCatalogFromStore(ItemCatalog? items, Func<string, bool> isRetired)
    {
        var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
        var load = store?.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
        if (load is null)
        {
            return new CardsCatalogSnapshot(
                ImmutableArray<CardCatalogEntry>.Empty,
                ImmutableDictionary<string, CardCatalogEntry>.Empty.WithComparers(StringComparer.Ordinal),
                ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
                0, 0, 0, 0, 0, 0, Available: false);
        }

        try
        {
            if (load.Invoke(store, ["divination_card_rewards", "card_id"])
                    is not IEnumerable<IReadOnlyDictionary<string, object?>> rewardRows
                || load.Invoke(store, ["drop_card_areas", "area_id, card_id"])
                    is not IEnumerable<IReadOnlyDictionary<string, object?>> areaRows)
            {
                return new CardsCatalogSnapshot(
                    ImmutableArray<CardCatalogEntry>.Empty,
                    ImmutableDictionary<string, CardCatalogEntry>.Empty.WithComparers(StringComparer.Ordinal),
                    ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
                    0, 0, 0, 0, 0, 0, Available: false);
            }

            int rawRewards = 0;
            int disabledExcluded = 0;
            int retiredExcluded = 0;
            int ambiguousNames = 0;
            var rewardsList = new List<IReadOnlyDictionary<string, object?>>();
            var nameToIds = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var r in rewardRows)
            {
                rawRewards++;
                rewardsList.Add(r);
                string cardId = r.TryGetValue("card_id", out var idObj) && idObj is string s ? s : "";
                string cardName = r.TryGetValue("card_name", out var nmObj) && nmObj is string ns ? ns : "";
                if (cardId.Length == 0 || cardName.Length == 0) continue;
                if (!nameToIds.TryGetValue(cardName, out var ids))
                    nameToIds[cardName] = ids = [];
                ids.Add(cardId);
            }

            var ambiguousNameSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (name, ids) in nameToIds)
            {
                if (ids.Count > 1)
                {
                    ambiguousNames++;
                    ambiguousNameSet.Add(name);
                }
            }

            int rawAreaLinks = 0;
            int unmatchedLinks = 0;
            var areasByCardId = new Dictionary<string, List<CardAreaLinkDto>>(StringComparer.Ordinal);
            var knownAreas = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);

            var worldAreaNames = new Dictionary<string, string>(StringComparer.Ordinal);
            if (ClientTables.TableOrNull("WorldAreas") is { } waTable)
            {
                foreach (var row in waTable)
                {
                    string id = row.TextOrNull("Id") ?? "";
                    string nm = row.TextOrNull("Name") ?? "";
                    if (id.Length > 0 && nm.Length > 0 && nm != "0")
                        worldAreaNames.TryAdd(id, nm);
                }
            }

            foreach (var a in areaRows)
            {
                rawAreaLinks++;
                bool areaEnabled = a.TryGetValue("enabled", out var enObj) && enObj is not null && Convert.ToInt32(enObj) != 0;
                if (!areaEnabled) continue;
                string areaId = a.TryGetValue("area_id", out var aidObj) && aidObj is string aStr ? aStr.Trim() : "";
                string cardName = a.TryGetValue("card_id", out var cnObj) && cnObj is string cStr ? cStr : "";
                int minTier = a.TryGetValue("min_map_tier", out var tObj) && tObj is not null ? Math.Clamp(Convert.ToInt32(tObj), 1, 16) : 1;
                if (areaId.Length == 0 || cardName.Length == 0) continue;

                if (!nameToIds.TryGetValue(cardName, out var targetIds) || targetIds.Count == 0)
                {
                    unmatchedLinks++;
                    continue;
                }
                if (targetIds.Count > 1)
                    continue;

                string targetId = targetIds[0];
                if (!areasByCardId.TryGetValue(targetId, out var aList))
                    areasByCardId[targetId] = aList = [];
                string? areaName = worldAreaNames.TryGetValue(areaId, out var resolvedArea) ? resolvedArea : null;
                aList.Add(new CardAreaLinkDto(areaId, minTier, areaName));
                knownAreas.Add(areaId);
            }

            var entries = new List<CardCatalogEntry>(rewardsList.Count);
            var byId = ImmutableDictionary.CreateBuilder<string, CardCatalogEntry>(StringComparer.Ordinal);

            foreach (var r in rewardsList)
            {
                bool enabled = r.TryGetValue("enabled", out var enObj) && enObj is not null && Convert.ToInt32(enObj) != 0;
                if (!enabled) { disabledExcluded++; continue; }

                string cardId = r.TryGetValue("card_id", out var idObj) && idObj is string s ? s : "";
                string cardName = r.TryGetValue("card_name", out var nmObj) && nmObj is string ns ? ns : "";
                if (cardId.Length == 0 || cardName.Length == 0 || ambiguousNameSet.Contains(cardName))
                    continue;
                if (isRetired(cardId))
                {
                    retiredExcluded++;
                    continue;
                }
                if (items is not null && items.ById(cardId) is not { Supported: true })
                    continue;

                int stack = r.TryGetValue("stack_size", out var stObj) && stObj is not null ? Math.Max(1, Convert.ToInt32(stObj)) : 1;
                string kind = r.TryGetValue("reward_kind", out var kObj) && kObj is string ks ? ks : "";
                string reward = r.TryGetValue("reward_name", out var rnObj) && rnObj is string rs ? rs : "";
                int count = r.TryGetValue("reward_count", out var rcObj) && rcObj is not null ? Math.Max(1, Convert.ToInt32(rcObj)) : 1;
                var areaLinks = areasByCardId.TryGetValue(cardId, out var al)
                    ? al.OrderBy(static x => x.Id, StringComparer.Ordinal).ToImmutableArray()
                    : ImmutableArray<CardAreaLinkDto>.Empty;

                var entry = new CardCatalogEntry(cardId, cardName, stack, kind, reward, count, areaLinks);
                entries.Add(entry);
                byId[cardId] = entry;
            }

            entries.Sort(static (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
            return new CardsCatalogSnapshot(
                [.. entries],
                byId.ToImmutable(),
                knownAreas.ToImmutable(),
                rawRewards,
                rawAreaLinks,
                unmatchedLinks,
                ambiguousNames,
                disabledExcluded,
                retiredExcluded,
                Available: true);
        }
        catch (Exception ex)
        {
            _ = ex;
            return new CardsCatalogSnapshot(
                ImmutableArray<CardCatalogEntry>.Empty,
                ImmutableDictionary<string, CardCatalogEntry>.Empty.WithComparers(StringComparer.Ordinal),
                ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal),
                0, 0, 0, 0, 0, 0, Available: false);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        _ = snap;
        var cat = GetCatalog();
        var items = _itemsProvider();
        var bases = new List<RecipeBaseMetaDto>(RecipesConfig.AllowedCurrencyIds.Length);
        foreach (string id in RecipesConfig.AllowedCurrencyIds)
        {
            if (_isRetired(id)) continue;
            var bt = items?.ById(id);
            if (items is not null && bt is not { Supported: true }) continue;
            int maxStack = bt is not null ? Math.Max(1, (int)bt.MaxStack) : RecipesConfig.MaxOutputCountFallback;
            string name = bt is not null && !string.IsNullOrWhiteSpace(bt.Name) ? bt.Name : id;
            bases.Add(new RecipeBaseMetaDto(id, name, maxStack));
        }

        return new
        {
            Cards = cat.Entries.Length,
            Areas = cat.KnownAreas.Count,
            ChanceUnit = "bps",
            MaxChanceBps = CardsConfig.MaxChanceBps,
            RawRewards = cat.RawRewardRows,
            RawAreaLinks = cat.RawAreaLinkRows,
            UnmatchedLinks = cat.UnmatchedLinks,
            Available = cat.Available,
            Bases = bases,
        };
    }

    public (CardCatalogEntry[] Rows, int Total, int Page) QueryCatalog(string query, int requestedPage, int pageSize)
    {
        var cat = GetCatalog();
        var matched = new List<CardCatalogEntry>();
        foreach (var e in cat.Entries)
        {
            if (query.Length > 0
                && !e.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !e.Reward.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !e.Kind.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !e.Areas.Any(a => a.Id.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            matched.Add(e);
        }

        int total = matched.Count;
        int totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        int page = Math.Clamp(requestedPage, 1, totalPages);
        int skip = (page - 1) * pageSize;
        var rows = matched.Skip(skip).Take(pageSize).ToArray();
        return (rows, total, page);
    }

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

        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activePlan, null);
            DisposeOne(ref _dropsSub);
            DisposeOne(ref _recipeSub);
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        v14ToDetach?.DetachCards(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    internal sealed record CompiledDropRule(string CardId, string AreaId, int MinTier, int ChanceBps);

    internal sealed record CompiledExchangeRule(string CardId, uint CardHash, int StackSize, string RewardBase, int Count);

    sealed record ActiveCardsPlan(
        ImmutableDictionary<string, ImmutableArray<CompiledDropRule>> DropsByArea,
        ImmutableArray<CompiledExchangeRule> Exchanges);

    sealed record PreparedCards(CardsConfig Config, ActiveCardsPlan? Plan);

    sealed class ActivationHandle(CardsEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
