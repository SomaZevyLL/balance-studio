using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// V14-18 League Calculations &amp; Rewards runtime engine:
/// - Publishes the 43 editable league encounter formulas (out of 45 owned rows across 15 League Hub cards)
///   atomically through <see cref="FormulaLabEngine"/> with strict §F template verification;
/// - Optionally subscribes to <see cref="GameEvents.RewardPool"/> strictly for <c>settlers_shipping_special_uniques</c>
///   matching the configured port and <c>quota == "1"</c>, appending at most one <see cref="RewardPolicy"/> stack to the roll result;
/// - Optionally subscribes to <see cref="GameEvents.HeistCurioRoll"/> to adjust compatible Grand Heist currency curio offers
///   in-place (<c>minimum</c> or <c>replace</c>) without adding/removing display cases or touching non-currency offers;
/// - Zero-allocation disabled hot paths (no event subscriptions while disabled, volatile early-outs on direct calls);
/// - Atomic rollback across formulas and hooks on error, and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class EncountersEngine : IDisposable
{
    static readonly HashSet<string> IncompatibleCurioCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Replica Unique",
        "Heist Unique",
        "Curio Replacement",
        "Experimented Base - Weapon",
        "Experimented Base - Shield",
        "Experimented Base - Jewellery",
        "Experimented",
        "Enchant",
        "Enchanted",
        "Trinket",
        "Scarab (stack of 1)",
    };

    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly Func<string, ItemCatalog.BaseType?>? _baseLookup;
    readonly Func<uint, ItemCatalog.BaseType?>? _baseLookupByHash;
    readonly Func<string, bool>? _isRetired;
    readonly IReadOnlyList<EncounterPortSpec>? _portsOverride;
    readonly object _gate = new();

    EncountersQuotaConfig? _activeQuota;
    EncountersCurioConfig? _activeCurio;
    IReadOnlyDictionary<string, JsonElement> _publishedFormulas = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
    IDisposable? _rewardPoolSub;
    IDisposable? _heistCurioSub;
    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    long _activationGen;
    int _disposed;

    public EncountersEngine(
        FormulaLabEngine formulaLab,
        Action<string> log,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<uint, ItemCatalog.BaseType?>? baseLookupByHash = null,
        Func<string, bool>? isRetired = null,
        IReadOnlyList<EncounterPortSpec>? portsOverride = null)
    {
        _formulaLab = formulaLab;
        _log = log;
        _baseLookup = baseLookup;
        _baseLookupByHash = baseLookupByHash;
        _isRetired = isRetired;
        _portsOverride = portsOverride;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsRewardPoolSubscribed { get { lock (_gate) return _rewardPoolSub is not null; } }
    public bool IsHeistCurioSubscribed { get { lock (_gate) return _heistCurioSub is not null; } }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(EncountersEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(EncountersConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-encounters] sheet registration warning: {ex.Message}");
            throw;
        }

        try
        {
            var v14Reg = v14Engine.Register(CreateDescriptor());
            lock (_gate)
            {
                _sheetRegistration = sheetReg;
                _v14Registration = v14Reg;
                _attachedV14 = v14Engine;
            }
            v14Engine.AttachEncounters(this);
            return v14Reg;
        }
        catch
        {
            try { sheetReg?.Dispose(); } catch { }
            throw;
        }
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = EncountersConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1418",
        TitleRu = "Расчёты лиг",
        TitleEn = "League calculations",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Encounters",
        DefaultConfig = static () => EncountersConfig.DefaultJsonElement,
        Validate = (raw, strict) => EncountersConfig.Validate(raw, strict, _baseLookup, _isRetired, _portsOverride),
        IsActive = el => EncountersConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired, _portsOverride) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildEncountersMetaFromContext(ctx, snap, this),
        DescribeChange = el => EncountersConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired, _portsOverride) ? c.DescribeChange() : null,
        BuildRules = el => EncountersConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired, _portsOverride) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(EncountersEngine));
        if (!EncountersConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err, _baseLookup, _isRetired, _portsOverride))
            throw new ArgumentException(err ?? "Invalid league calculations configuration.");

        if (parsed.HasActiveFormulas)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!EncountersConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown league calculation '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr, spec.PreserveNegativeSign))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
            }
        }

        if (parsed.HasActiveQuota)
        {
            var ports = _portsOverride ?? EncountersConfig.ResolvePorts();
            if (!EncountersConfig.IsKnownPort(parsed.Quota.Port, ports))
                throw new ArgumentException($"Unknown shipping port '{parsed.Quota.Port}'.");
            if (!RewardPolicy.TryResolve(parsed.Quota.ItemKey, parsed.Quota.Count, out _, out _, out string? qErr, _baseLookup, _isRetired))
                throw new ArgumentException(qErr ?? "Invalid port quota bonus reward.");
        }

        if (parsed.HasActiveCurio)
        {
            if (string.Equals(parsed.Curio.Mode, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal)
                || parsed.Curio.ItemKey is not null)
            {
                if (!RewardPolicy.TryResolve(parsed.Curio.ItemKey, parsed.Curio.Count, out _, out _, out string? cErr, _baseLookup, _isRetired))
                    throw new ArgumentException(cErr ?? "Invalid Grand Heist curio reward.");
            }
            else
            {
                int maxStack = RewardPolicy.MaxAllowedStack(_baseLookup, _isRetired);
                if (parsed.Curio.Count < 1 || parsed.Curio.Count > maxStack)
                    throw new ArgumentException($"Grand Heist curio count must be between 1 and {maxStack}.");
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(EncountersEngine));
        var cfg = prepared as EncountersConfig ?? EncountersConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(EncountersEngine));

            var prevFormulas = _publishedFormulas;
            var prevQuota = _activeQuota;
            var prevCurio = _activeCurio;

            // 1. Publish or clear formulas first; if FormulaLab rejects (e.g., 409 conflict), hooks remain untouched.
            var nextFormulas = cfg.HasActiveFormulas
                ? cfg.ToJsonElementValues()
                : new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            FormulaApplyResult res = cfg.HasActiveFormulas
                ? _formulaLab.ApplySheetValues(EncountersConfig.SectionSlug, nextFormulas)
                : _formulaLab.ClearSheet(EncountersConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish league calculations.");
            }

            // 2. Sync RewardPool & HeistCurioRoll subscriptions; compensate formulas & hooks on any failure.
            try
            {
                SyncQuotaSubscriptionLocked(cfg.HasActiveQuota ? cfg.Quota : null, ownerId);
                SyncCurioSubscriptionLocked(cfg.HasActiveCurio ? cfg.Curio : null, ownerId);
                _publishedFormulas = nextFormulas;
            }
            catch
            {
                try { SyncQuotaSubscriptionLocked(prevQuota, ownerId); } catch { }
                try { SyncCurioSubscriptionLocked(prevCurio, ownerId); } catch { }
                try
                {
                    if (!_formulaLab.IsDisposed)
                    {
                        if (prevFormulas.Count > 0) _formulaLab.ApplySheetValues(EncountersConfig.SectionSlug, prevFormulas);
                        else _formulaLab.ClearSheet(EncountersConfig.SectionSlug);
                    }
                }
                catch { }
                throw;
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void SyncQuotaSubscriptionLocked(EncountersQuotaConfig? target, string ownerId)
    {
        if (target is not null)
        {
            Volatile.Write(ref _activeQuota, target);
            _rewardPoolSub ??= GameEvents.RewardPool.Add(ownerId, OnRewardPool);
        }
        else
        {
            Volatile.Write(ref _activeQuota, null);
            var oldSub = _rewardPoolSub;
            _rewardPoolSub = null;
            oldSub?.Dispose();
        }
    }

    void SyncCurioSubscriptionLocked(EncountersCurioConfig? target, string ownerId)
    {
        if (target is not null)
        {
            Volatile.Write(ref _activeCurio, target);
            _heistCurioSub ??= GameEvents.HeistCurioRoll.Add(ownerId, OnHeistCurioRoll);
        }
        else
        {
            Volatile.Write(ref _activeCurio, null);
            var oldSub = _heistCurioSub;
            _heistCurioSub = null;
            oldSub?.Dispose();
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;
            ClearRuntimeLocked();
        }
    }

    void ClearRuntimeLocked()
    {
        Volatile.Write(ref _activeQuota, null);
        Volatile.Write(ref _activeCurio, null);
        _publishedFormulas = new Dictionary<string, JsonElement>(StringComparer.Ordinal);

        var rSub = _rewardPoolSub;
        _rewardPoolSub = null;
        try { rSub?.Dispose(); } catch { }

        var hSub = _heistCurioSub;
        _heistCurioSub = null;
        try { hSub?.Dispose(); } catch { }

        try
        {
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(EncountersConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-encounters] clear sheet warning: {ex.Message}");
        }
    }

    void OnRewardPool(RewardPoolRoll roll) => TryApplyRewardPool(roll);

    /// <summary>
    /// Hot-path Settlers shipping quota bonus handler. Allocates zero bytes when disabled or on unrelated pools.
    /// Appends at most one verified stack to <paramref name="roll"/> when pool is <c>settlers_shipping_special_uniques</c>,
    /// port matches, and <c>quota == "1"</c>. Mutates only <paramref name="roll"/> (no external grants).
    /// </summary>
    public bool TryApplyRewardPool(RewardPoolRoll? roll)
    {
        var quota = Volatile.Read(ref _activeQuota);
        if (quota is null || roll is null)
            return false;

        if (!string.Equals(roll.PoolId, EncountersConfig.SettlersShippingPoolId, StringComparison.Ordinal))
            return false;

        if (!roll.Details.TryGetValue("port", out string? portId)
            || !string.Equals(portId, quota.Port, StringComparison.Ordinal))
        {
            return false;
        }

        if (!roll.Details.TryGetValue("quota", out string? quotaFlag)
            || !string.Equals(quotaFlag, "1", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            int playerLevel = roll.Player?.Pools?.Level ?? 73;
            int itemLevel = Math.Clamp(Math.Max(75, playerLevel + 2), 68, 86);
            if (!RewardPolicy.TryCreateStack(quota.ItemKey, quota.Count, (byte)itemLevel, out var stack, out _, _baseLookup, _isRetired)
                || stack is null)
            {
                return false;
            }
            PolishLoot.ReserveQuota(roll.Rewards, stack);
            roll.Rewards.Add(stack);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[v14-encounters] port quota bonus skipped: {ex.Message}");
            return false;
        }
    }

    void OnHeistCurioRoll(HeistCurioRollContext context) => TryApplyHeistCurioRoll(context);

    /// <summary>
    /// Hot-path Grand Heist Blueprint curio display case handler. Allocates zero bytes when disabled.
    /// Never adds or removes display cases; adjusts only compatible unpersisted currency offers in-place
    /// and leaves incompatible offers completely intact.
    /// </summary>
    public bool TryApplyHeistCurioRoll(HeistCurioRollContext? context)
    {
        var curio = Volatile.Read(ref _activeCurio);
        if (curio is null || context is null || context.Offers is null || context.Offers.Count == 0)
            return false;

        if (context.AreaLevel is < 1 or > 100)
            return false;

        bool anyChanged = false;
        var retiredCheck = _isRetired ?? RewardPolicy.DefaultIsRetired;
        var hashLookup = _baseLookupByHash ?? RewardPolicy.DefaultBaseLookupByHash;

        for (int i = 0; i < context.Offers.Count; i++)
        {
            var offer = context.Offers[i];
            if (offer is null || offer.Item is null)
                continue;

            try
            {
                if (TryAdjustSingleOffer(offer, curio, context.AreaLevel, retiredCheck, hashLookup))
                    anyChanged = true;
            }
            catch (Exception ex)
            {
                _log($"[v14-encounters] curio offer skipped: {ex.Message}");
            }
        }

        return anyChanged;
    }

    bool TryAdjustSingleOffer(
        HeistCurioOffer offer,
        EncountersCurioConfig curio,
        int areaLevel,
        Func<string, bool> retiredCheck,
        Func<uint, ItemCatalog.BaseType?> hashLookup)
    {
        var srcBase = offer.Type ?? hashLookup(offer.Item.TypeHash);
        if (srcBase is null || !srcBase.Supported || string.IsNullOrWhiteSpace(srcBase.Id))
            return false;

        if (retiredCheck(srcBase.Id))
            return false;

        if (!RewardPolicy.IsCompatibleAreaLevel(srcBase, areaLevel))
            return false;

        if (offer.Item.Rarity != ItemRarity.Normal || offer.Item.Components.Contains("HeistObjective"))
            return false;

        if (!srcBase.Id.StartsWith(RewardPolicy.CurrencyPrefix, StringComparison.Ordinal))
            return false;

        if (!string.IsNullOrWhiteSpace(offer.Category) && IncompatibleCurioCategories.Contains(offer.Category.Trim()))
            return false;

        if (string.Equals(curio.Mode, EncountersCurioConfig.ModeMinimum, StringComparison.Ordinal))
        {
            // Minimum mode applies strictly to approved RewardPolicy currency stacks.
            if (!RewardPolicy.IsAllowedKey(srcBase.Id))
                return false;
            if (!string.IsNullOrEmpty(curio.ItemKey) && !string.Equals(srcBase.Id, curio.ItemKey, StringComparison.Ordinal))
                return false;

            int maxStack = Math.Max(1, (int)srcBase.MaxStack);
            int targetStack = Math.Min(maxStack, Math.Max((int)offer.Item.StackSize, curio.Count));
            if (targetStack <= offer.Item.StackSize)
                return false;

            offer.Item = offer.Item with { StackSize = (ushort)targetStack };
            offer.Type = srcBase;
            return true;
        }

        if (string.Equals(curio.Mode, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal))
        {
            if (!RewardPolicy.TryResolve(curio.ItemKey, curio.Count, out var targetBase, out _, out _, _baseLookup, _isRetired)
                || targetBase is null)
            {
                return false;
            }

            if (!RewardPolicy.IsCompatibleAreaLevel(targetBase, areaLevel))
                return false;

            if (!RewardPolicy.TryCreateStack(curio.ItemKey, curio.Count, (byte)areaLevel, out var replacement, out _, _baseLookup, _isRetired)
                || replacement is null)
            {
                return false;
            }

            string targetLabel = !string.IsNullOrWhiteSpace(targetBase.Name)
                ? targetBase.Name
                : (RewardPolicy.ByItemKey.TryGetValue(targetBase.Id, out var spec) ? spec.NameEn : targetBase.Id);
            string targetCategory = curio.Count > 1 ? "Common currency stack" : "Rare currency";

            offer.Item = replacement;
            offer.Type = targetBase;
            offer.Category = targetCategory;
            offer.Label = targetLabel;
            return true;
        }

        return false;
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[EncountersConfig.Rows.Count];
        for (int i = 0; i < EncountersConfig.Rows.Count; i++)
        {
            var r = EncountersConfig.Rows[i];
            string league = EncountersConfig.LeagueByRowId[r.Id];
            string group = EncountersConfig.GroupByRowId.TryGetValue(r.Id, out string? g) ? g : "rewards";

            if (r.Mode == FormulaMode.R)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    League = league,
                    Mode = "R",
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
            else if (r.Mode == FormulaMode.L)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    League = league,
                    Mode = "L",
                    Unit = "",
                    Base = (int?)null,
                    Min = 1,
                    Max = 20,
                    Step = 1,
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
            else if (r.Mode == FormulaMode.Depth)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    League = league,
                    Mode = "Depth",
                    Unit = "%",
                    Fields = new object[]
                    {
                        new { Key = "start", Base = EncountersConfig.DefaultDepthStart, Min = EncountersConfig.MinDepthStart, Max = EncountersConfig.MaxDepthStart, Step = 1 },
                        new { Key = "scale", Base = 100, Min = 50, Max = 150, Step = 1 },
                    },
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
            else
            {
                var (min, max) = FormulaTemplateEngine.GetPercentBounds(r.Mode);
                rows[i] = new
                {
                    Id = r.Id,
                    League = league,
                    Mode = r.Mode.ToString(),
                    Unit = string.IsNullOrEmpty(r.Unit) ? "%" : r.Unit,
                    Base = 100,
                    Min = min,
                    Max = max,
                    Step = 1,
                    MinPositive = r.MinPositive > 1 ? (int?)r.MinPositive : null,
                    PreserveNegativeSign = r.PreserveNegativeSign ? (bool?)true : null,
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
        }

        var leagues = new object[EncountersConfig.Leagues.Count];
        for (int i = 0; i < EncountersConfig.Leagues.Count; i++)
        {
            var lg = EncountersConfig.Leagues[i];
            leagues[i] = new
            {
                Id = lg.Id,
                NameRu = lg.NameRu,
                NameEn = lg.NameEn,
                Route = $"leagues/{lg.Id}/calculations",
            };
        }

        var presets = new object[EncountersConfig.Presets.Count];
        for (int i = 0; i < EncountersConfig.Presets.Count; i++)
        {
            var p = EncountersConfig.Presets[i];
            presets[i] = new
            {
                Id = p.Id,
                TitleRu = p.TitleRu,
                TitleEn = p.TitleEn,
                Values = p.Values,
            };
        }

        var resolvedPorts = _portsOverride ?? EncountersConfig.ResolvePorts();
        var ports = new object[resolvedPorts.Count];
        for (int i = 0; i < resolvedPorts.Count; i++)
        {
            var pt = resolvedPorts[i];
            ports[i] = new
            {
                Id = pt.Id,
                NameRu = pt.NameRu,
                NameEn = pt.NameEn,
                IsKarui = pt.IsKarui,
            };
        }

        var (bonusItems, maxStack) = RewardPolicy.BuildMeta(_baseLookup, _isRetired);

        return new
        {
            Leagues = leagues,
            Rows = rows,
            Presets = presets,
            Ports = ports,
            BonusItems = bonusItems,
            MaxStack = maxStack,
            MaxAllowedStack = RewardPolicy.MaxAllowedStack(_baseLookup, _isRetired),
            CurioModes = new[] { EncountersCurioConfig.ModeMinimum, EncountersCurioConfig.ModeReplace },
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? sheetReg;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            ClearRuntimeLocked();
            sheetReg = _sheetRegistration;
            _sheetRegistration = null;
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachEncounters(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(EncountersEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
