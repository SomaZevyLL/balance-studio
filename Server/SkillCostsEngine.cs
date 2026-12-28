using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-11 Skills and summons runtime engine:
/// - Registers the 13 Vaal/mana/reservation/summon/cooldown/area/projectile/chain/aura <c>fx_quantities</c> rows
///   as a sheet in <see cref="FormulaLabEngine"/> (under parent tab <c>gems</c> -> <c>#gems/skills</c>);
/// - Subscribes to <see cref="GameEvents.Stats"/> strictly ONLY when at least one summon-family bonus (&gt; 0)
///   is active, applying a pre-built immutable array with zero allocations and never touching monsters or
///   <c>BaseTotalNumberOfSigilsAllowed</c>;
/// - Atomically compensates formulas if the stats subscription step fails, and releases all handles on Dispose.
/// </summary>
public sealed class SkillCostsEngine : IDisposable
{
    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    IDisposable? _statsSubscription;
    V14Engine? _attachedV14;
    SkillCostsConfig _lastCommitted = SkillCostsConfig.Default;
    (uint StatId, int Delta)[] _activeBonusStats = [];
    long _activationGen;
    int _activeFlag;
    int _disposed;

    internal Action? BeforeStatsCommitHook { get; set; }

    public SkillCostsEngine(FormulaLabEngine formulaLab, Action<string> log)
    {
        _formulaLab = formulaLab;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public bool HasStatsSubscription
    {
        get { lock (_gate) return _statsSubscription is not null; }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SkillCostsEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(SkillCostsConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-skills] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachSkillCosts(this);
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
        Slug = SkillCostsConfig.SectionSlug,
        ParentTab = "gems",
        PresetScope = "gems",
        TargetKey = "v1411",
        TitleRu = "Навыки и призыв",
        TitleEn = "Skills and summons",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Skills",
        DefaultConfig = static () => SkillCostsConfig.DefaultJsonElement,
        Validate = SkillCostsConfig.Validate,
        IsActive = static el => SkillCostsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildSkillCostsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => SkillCostsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => SkillCostsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SkillCostsEngine));
        if (!SkillCostsConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid skills configuration.");

        Formula? compiledVaalCost = null;
        Formula? compiledVaalCap = null;

        if (parsed.HasActiveFormulas)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!SkillCostsConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown skill formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out var decF, out _, out string? compErr, spec.PreserveNegativeSign))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");

                if (id == SkillCostsConfig.VaalCostId) compiledVaalCost = decF;
                else if (id == SkillCostsConfig.VaalCapacityId) compiledVaalCap = decF;
            }

            if (compiledVaalCost is not null || compiledVaalCap is not null)
            {
                foreach (var (baseCost, storedUses) in new[] { (0, 2), (1, 1), (20, 0), (20, 1), (20, 2), (20, 3) })
                {
                    int req = compiledVaalCost is not null
                        ? (int)Math.Clamp(compiledVaalCost.Run([baseCost]), 0m, int.MaxValue)
                        : baseCost;
                    int rawCap = (int)Math.Clamp((long)req * storedUses, 0L, int.MaxValue);
                    int cap = compiledVaalCap is not null
                        ? (int)Math.Clamp(compiledVaalCap.Run([rawCap, req, storedUses]), 0m, int.MaxValue)
                        : rawCap;
                    if (!SkillCostsConfig.ValidateVaalSoulPair(baseCost, storedUses, req, cap, out string? pairErr))
                        throw new ArgumentException(pairErr ?? "Invalid Vaal soul cost/capacity pair.");
                }
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SkillCostsEngine));
        var cfg = prepared as SkillCostsConfig ?? SkillCostsConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(SkillCostsEngine));
            var prev = _lastCommitted;
            var prevBonusStats = Volatile.Read(ref _activeBonusStats);

            // Step 1: Publish or clear §F formula sheet atomically.
            FormulaApplyResult res = cfg.HasActiveFormulas
                ? _formulaLab.ApplySheetValues(SkillCostsConfig.SectionSlug, cfg.ToJsonElementValues())
                : _formulaLab.ClearSheet(SkillCostsConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish skill formulas.");
            }

            // Step 2: Subscribe/update/unsubscribe GameEvents.Stats strictly when bonuses are non-empty;
            // compensate Step 1 on any failure.
            try
            {
                BeforeStatsCommitHook?.Invoke();
                var nextBonusStats = cfg.BuildBonusStatsArray();
                if (nextBonusStats.Length > 0)
                {
                    Volatile.Write(ref _activeBonusStats, nextBonusStats);
                    _statsSubscription ??= GameEvents.Stats.Add(ownerId, OnStats);
                }
                else
                {
                    Volatile.Write(ref _activeBonusStats, []);
                    var oldSub = _statsSubscription;
                    _statsSubscription = null;
                    oldSub?.Dispose();
                }
            }
            catch
            {
                Volatile.Write(ref _activeBonusStats, prevBonusStats);
                if (prevBonusStats.Length == 0 && _statsSubscription is not null)
                {
                    try { _statsSubscription.Dispose(); } catch { }
                    _statsSubscription = null;
                }
                try
                {
                    if (!_formulaLab.IsDisposed)
                    {
                        if (prev.HasActiveFormulas)
                            _formulaLab.ApplySheetValues(SkillCostsConfig.SectionSlug, prev.ToJsonElementValues());
                        else
                            _formulaLab.ClearSheet(SkillCostsConfig.SectionSlug);
                    }
                }
                catch (Exception rbEx)
                {
                    _log($"[v14-skills] formula rollback warning after stats error: {rbEx.Message}");
                }
                throw;
            }

            _lastCommitted = cfg;
            Volatile.Write(ref _activeFlag, cfg.HasActiveEffect ? 1 : 0);
            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    internal void ApplyBonusStatsToSheet(StatSheet sheet) => OnStats(sheet);

    void OnStats(StatSheet sheet)
    {
        var entries = Volatile.Read(ref _activeBonusStats);
        for (int i = 0; i < entries.Length; i++)
            sheet.Add(entries[i].StatId, entries[i].Delta);
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;

            _lastCommitted = SkillCostsConfig.Default;
            Volatile.Write(ref _activeBonusStats, []);
            Volatile.Write(ref _activeFlag, 0);

            var oldSub = _statsSubscription;
            _statsSubscription = null;
            try { oldSub?.Dispose(); }
            catch (Exception ex) { _log($"[v14-skills] stats unsubscribe warning: {ex.Message}"); }

            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(SkillCostsConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[SkillCostsConfig.Rows.Count];
        for (int i = 0; i < SkillCostsConfig.Rows.Count; i++)
        {
            var r = SkillCostsConfig.Rows[i];
            string group = SkillCostsConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "vaal";
            if (r.Mode == FormulaMode.L)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "L",
                    Unit = r.Unit,
                    Base = (int?)null,
                    Min = 1,
                    Max = 20,
                    Step = 1,
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
            else if (r.Mode == FormulaMode.Plus)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "Plus",
                    Unit = r.Unit,
                    Base = 0,
                    Min = 0,
                    Max = 3,
                    Step = 1,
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
                    Mode = r.Mode.ToString(),
                    Unit = string.IsNullOrEmpty(r.Unit) ? "%" : r.Unit,
                    Base = 100,
                    Min = min,
                    Max = max,
                    Step = 1,
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
        }

        var bonus = new object[SkillCostsConfig.BonusSpecs.Count];
        for (int i = 0; i < SkillCostsConfig.BonusSpecs.Count; i++)
        {
            var b = SkillCostsConfig.BonusSpecs[i];
            bonus[i] = new
            {
                Key = b.Key,
                Base = 0,
                Min = SkillCostsConfig.MinBonus,
                Max = SkillCostsConfig.MaxBonus,
                Step = 1,
                PerEnemy = b.PerEnemy,
                LabelRu = b.LabelRu,
                LabelEn = b.LabelEn,
            };
        }

        var presets = new object[SkillCostsConfig.Presets.Count];
        for (int i = 0; i < SkillCostsConfig.Presets.Count; i++)
        {
            var p = SkillCostsConfig.Presets[i];
            presets[i] = new
            {
                Id = p.Id,
                TitleRu = p.TitleRu,
                TitleEn = p.TitleEn,
                Values = p.Values,
            };
        }

        return new
        {
            Rows = rows,
            Bonus = bonus,
            Presets = presets,
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? statsSub;
        IDisposable? sheetReg;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            _lastCommitted = SkillCostsConfig.Default;
            Volatile.Write(ref _activeBonusStats, []);
            Volatile.Write(ref _activeFlag, 0);
            statsSub = _statsSubscription;
            _statsSubscription = null;
            sheetReg = _sheetRegistration;
            _sheetRegistration = null;
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try { statsSub?.Dispose(); }
        catch (Exception ex) { _log($"[v14-skills] stats dispose warning: {ex.Message}"); }

        try
        {
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(SkillCostsConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-skills] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachSkillCosts(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(SkillCostsEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
