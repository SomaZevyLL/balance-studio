using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-09 Charges runtime engine:
/// - Registers the 7 charge/rage <c>fx_quantities</c> rows as a sheet in <see cref="FormulaLabEngine"/>;
/// - Scales the 8 per-charge <c>fx_modifiers</c> groups (12 rows) via <see cref="ChargeEffects.AddOverlay"/>
///   using a runtime reflection bridge (since <c>GameServer.Storage</c> is runtime-only for mod scripts);
/// - Publishes formulas first then overlay under a single lock, verifies both Active/Text and overlay groups,
///   rolls back in reverse order on failure, and halts retries on rollback conflict;
/// - Zero-allocation disabled path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class ChargesEngine : IDisposable
{
    sealed record PreparedCharges(
        ChargesConfig Config,
        IReadOnlyList<ChargePerRowSnapshot> OverlayRows,
        IReadOnlyDictionary<string, string> ExpectedExpressions);

    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly Func<IReadOnlyList<ChargePerRowSnapshot>> _fxPerRowsProvider;
    readonly Func<string, IReadOnlyList<ChargePerRowSnapshot>, IDisposable> _addOverlay;
    readonly bool _usesCustomOverlayTransport;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    IDisposable? _overlayHandle;
    V14Engine? _attachedV14;
    ChargesConfig _lastCommitted = ChargesConfig.Default;
    IReadOnlyList<ChargePerRowSnapshot> _lastOverlayRows = [];
    IReadOnlyDictionary<string, string> _lastExpectedExprs = new Dictionary<string, string>(StringComparer.Ordinal);
    long _activationGen;
    int _activeFlag;
    int _conflictHalted;
    int _disposed;

    internal Action? BeforeFormulaCommitHook { get; set; }
    internal Action? BeforeOverlayCommitHook { get; set; }
    internal Action? AfterOverlayCommitHook { get; set; }
    internal Action? BeforeRollbackRestoreHook { get; set; }

    public ChargesEngine(
        FormulaLabEngine formulaLab,
        Action<string> log,
        Func<IReadOnlyList<ChargePerRowSnapshot>>? fxPerRowsProvider = null,
        Func<string, IReadOnlyList<ChargePerRowSnapshot>, IDisposable>? addOverlayOverride = null)
    {
        _formulaLab = formulaLab;
        _log = log;
        _fxPerRowsProvider = fxPerRowsProvider ?? ReadFxPerRowsFromGameData;
        _usesCustomOverlayTransport = addOverlayOverride is not null;
        _addOverlay = addOverlayOverride ?? AddChargeEffectsOverlayReflection;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public bool IsConflictHalted => Volatile.Read(ref _conflictHalted) != 0;

    public bool HasActiveOverlayHandle
    {
        get { lock (_gate) return _overlayHandle is not null; }
    }

    internal void ClearConflictHalt() => Volatile.Write(ref _conflictHalted, 0);

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ChargesEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(ChargesConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-charges] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachCharges(this);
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
        Slug = ChargesConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1409",
        TitleRu = "Заряды",
        TitleEn = "Charges",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Charges",
        DefaultConfig = static () => ChargesConfig.DefaultJsonElement,
        Validate = ChargesConfig.Validate,
        IsActive = static el => ChargesConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildChargesMetaFromContext(ctx, snap, this),
        DescribeChange = static el => ChargesConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => ChargesConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ChargesEngine));
        if (IsConflictHalted)
            throw new InvalidOperationException("Previous charges rollback failed; updates are halted until resolved.");

        if (!ChargesConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid charges configuration.");

        var expectedExprs = new Dictionary<string, string>(StringComparer.Ordinal);
        if (parsed.HasActiveFormulas)
        {
            foreach (var (id, rawVal) in parsed.Values)
            {
                if (!ChargesConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown charge formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr, spec.PreserveNegativeSign))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
                expectedExprs[id] = expr;
            }
        }

        IReadOnlyList<ChargePerRowSnapshot> overlayRows = [];
        if (parsed.HasActiveScales)
        {
            overlayRows = BuildValidatedOverlayRows(parsed.Scales);
        }

        return new PreparedCharges(parsed, overlayRows, expectedExprs);
    }

    IReadOnlyList<ChargePerRowSnapshot> BuildValidatedOverlayRows(IReadOnlyDictionary<string, int> scales)
    {
        var liveRows = _fxPerRowsProvider();
        if (liveRows is null || liveRows.Count == 0)
            throw new InvalidOperationException("Per-charge modifier rows are unavailable in GameData.");

        // Strictly group only the 8 allowed groups by Stat, sorted by Ord; never touch conditional sources outside them.
        var grouped = new Dictionary<string, List<ChargePerRowSnapshot>>(StringComparer.Ordinal);
        foreach (var row in liveRows)
        {
            if (!ChargesConfig.ScaleGroupByStat.ContainsKey(row.Stat))
                continue;
            if (!grouped.TryGetValue(row.Stat, out var list))
            {
                list = [];
                grouped[row.Stat] = list;
            }
            list.Add(row);
        }

        foreach (var list in grouped.Values)
            list.Sort((a, b) => a.Ord.CompareTo(b.Ord));

        var built = new List<ChargePerRowSnapshot>();
        foreach (var groupSpec in ChargesConfig.ScaleGroups)
        {
            if (!scales.TryGetValue(groupSpec.Stat, out int pct) || pct == 100)
                continue;

            if (!grouped.TryGetValue(groupSpec.Stat, out var srcRows) || srcRows.Count != groupSpec.RowCount)
            {
                throw new InvalidOperationException(
                    $"Per-charge modifier group '{groupSpec.Stat}' expected {groupSpec.RowCount} row(s), found {srcRows?.Count ?? 0}.");
            }

            double firstScale = srcRows[0].Scale;
            string firstPer = srcRows[0].Per;
            if (!double.IsFinite(firstScale) || string.IsNullOrWhiteSpace(firstPer))
                throw new InvalidOperationException($"Per-charge modifier group '{groupSpec.Stat}' has invalid base metadata.");

            foreach (var row in srcRows)
            {
                if (!double.IsFinite(row.Scale) || row.Scale != firstScale
                    || !string.Equals(row.Per, firstPer, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(row.Target))
                {
                    throw new InvalidOperationException(
                        $"Per-charge modifier group '{groupSpec.Stat}' has inconsistent Scale/Per across ord rows.");
                }

                double scaled = row.Scale * pct / 100d;
                if (!double.IsFinite(scaled))
                    throw new ArgumentException($"Non-finite scaled value for '{groupSpec.Stat}'.");

                built.Add(row with { Scale = scaled });
            }
        }

        return built;
    }

    IDisposable CommitActivation(object? preparedObj, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ChargesEngine));
        if (IsConflictHalted)
            throw new InvalidOperationException("Previous charges rollback failed; updates are halted until resolved.");

        var prepared = preparedObj as PreparedCharges
            ?? new PreparedCharges(ChargesConfig.Default, [], new Dictionary<string, string>(StringComparer.Ordinal));
        var cfg = prepared.Config;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(ChargesEngine));
            if (IsConflictHalted)
                throw new InvalidOperationException("Previous charges rollback failed; updates are halted until resolved.");

            var prev = _lastCommitted;
            var prevOverlayRows = _lastOverlayRows;
            var prevOverlayHandle = _overlayHandle;
            var prevExpectedExprs = _lastExpectedExprs;

            // Step 1: Publish or clear §F formula sheet atomically.
            BeforeFormulaCommitHook?.Invoke();
            FormulaApplyResult res = cfg.HasActiveFormulas
                ? _formulaLab.ApplySheetValues(ChargesConfig.SectionSlug, cfg.Values)
                : _formulaLab.ClearSheet(ChargesConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish charges formulas.");
            }

            // Step 2: Publish or clear ChargeEffects overlay; verify BOTH formulas and overlay; compensate on any failure.
            IDisposable? newOverlayHandle = null;
            bool prevDisposed = false;
            try
            {
                BeforeOverlayCommitHook?.Invoke();

                if (prepared.OverlayRows.Count > 0)
                {
                    newOverlayHandle = _addOverlay(ownerId, prepared.OverlayRows);
                    _overlayHandle = newOverlayHandle;
                    if (prevOverlayHandle is not null)
                    {
                        prevOverlayHandle.Dispose();
                        prevDisposed = true;
                    }
                }
                else
                {
                    if (prevOverlayHandle is not null)
                    {
                        prevOverlayHandle.Dispose();
                        prevDisposed = true;
                    }
                    _overlayHandle = null;
                }

                AfterOverlayCommitHook?.Invoke();

                // Dual verification before confirming state & revision.
                VerifyFormulasPublished(prepared.ExpectedExpressions);
                VerifyOverlayApplied(prepared.OverlayRows, ownerId);
            }
            catch (Exception ex)
            {
                // Reverse-order compensation: overlay first, then formulas; verify restored state!
                bool rollbackOk = true;
                try
                {
                    if (newOverlayHandle is not null)
                    {
                        if (ReferenceEquals(_overlayHandle, newOverlayHandle))
                            _overlayHandle = null;
                        newOverlayHandle.Dispose();
                    }

                    BeforeRollbackRestoreHook?.Invoke();

                    if (prevDisposed && prevOverlayRows.Count > 0)
                    {
                        _overlayHandle = _addOverlay(ownerId, prevOverlayRows);
                    }
                    else if (!prevDisposed)
                    {
                        _overlayHandle = prevOverlayHandle;
                    }

                    VerifyOverlayApplied(prevOverlayRows, ownerId);
                }
                catch (Exception rbOvEx)
                {
                    rollbackOk = false;
                    _log($"[v14-charges] overlay rollback failed: {rbOvEx.Message}");
                }

                try
                {
                    if (!_formulaLab.IsDisposed)
                    {
                        FormulaApplyResult rbRes = prev.HasActiveFormulas
                            ? _formulaLab.ApplySheetValues(ChargesConfig.SectionSlug, prev.Values)
                            : _formulaLab.ClearSheet(ChargesConfig.SectionSlug);
                        if (!rbRes.Ok)
                            rollbackOk = false;
                        else
                            VerifyFormulasPublished(prevExpectedExprs);
                    }
                }
                catch (Exception rbFEx)
                {
                    rollbackOk = false;
                    _log($"[v14-charges] formula rollback failed: {rbFEx.Message}");
                }

                if (!rollbackOk)
                {
                    Volatile.Write(ref _conflictHalted, 1);
                    throw new InvalidOperationException(
                        "Charges rollback could not restore prior formulas and overlay; retries halted due to conflict.", ex);
                }

                throw;
            }

            _lastCommitted = cfg;
            _lastOverlayRows = prepared.OverlayRows;
            _lastExpectedExprs = prepared.ExpectedExpressions;
            Volatile.Write(ref _activeFlag, cfg.HasActiveEffect ? 1 : 0);
            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void VerifyFormulasPublished(IReadOnlyDictionary<string, string> expectedExprs)
    {
        foreach (var (id, expectedExpr) in expectedExprs)
        {
            var snap = FormulaLabEngine.ReadEffectiveSnapshot(id, _formulaLab.VerificationLeague);
            if (!snap.Consistent || !snap.Active || !string.Equals(snap.Text, expectedExpr, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Charges formula verification failed for '{id}' (active={snap.Active}).");
            }
        }
    }

    void VerifyOverlayApplied(IReadOnlyList<ChargePerRowSnapshot> expectedRows, string ownerId)
    {
        if (_usesCustomOverlayTransport || expectedRows.Count == 0)
            return;

        if (!ChargeEffects.HasOverlays)
            throw new InvalidOperationException("ChargeEffects overlay handle is not active after publication.");

        var league = (Program.ViewOf.Value ?? Program.ActingPlayer.Value)?.LeagueModule ?? GameArea.Current?.League;
        // ActivePerCharge only exposes the ambient table. A listed overlay
        // cannot appear in the global HTTP context, even after AddOverlay succeeds.
        if (league is null && _formulaLab.VerificationLeague is not null) return;
        if (league is not null
            && !league.Modules.Contains(ownerId)
            && !string.Equals(league.Id, ownerId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var stats = Program.Stats;
        if (stats is null || stats.Names.Count == 0)
            return;

        var activeRules = ChargeEffects.ActivePerCharge;
        var byStat = new Dictionary<uint, ChargeEffects.Rule>(activeRules.Count);
        foreach (var r in activeRules)
            byStat[r.Stat] = r;

        foreach (var grp in expectedRows.GroupBy(r => r.Stat, StringComparer.Ordinal))
        {
            uint? key = stats.Key(grp.Key);
            if (key is null) continue;
            var expectedList = grp.ToList();
            if (!byStat.TryGetValue(key.Value, out var rule))
                throw new InvalidOperationException($"ChargeEffects active rules missing '{grp.Key}'.");
            if (rule.Targets.Length != expectedList.Count || Math.Abs(rule.Scale - expectedList[0].Scale) > 1e-6)
            {
                throw new InvalidOperationException(
                    $"ChargeEffects verification mismatch for '{grp.Key}' (expected scale {expectedList[0].Scale}, targets {expectedList.Count}).");
            }
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;

            var oldOverlay = _overlayHandle;
            _overlayHandle = null;
            try { oldOverlay?.Dispose(); }
            catch (Exception ex) { _log($"[v14-charges] overlay dispose warning: {ex.Message}"); }

            _lastCommitted = ChargesConfig.Default;
            _lastOverlayRows = [];
            _lastExpectedExprs = new Dictionary<string, string>(StringComparer.Ordinal);
            Volatile.Write(ref _activeFlag, 0);

            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(ChargesConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[ChargesConfig.Rows.Count];
        for (int i = 0; i < ChargesConfig.Rows.Count; i++)
        {
            var r = ChargesConfig.Rows[i];
            string group = ChargesConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "duration";
            if (r.Mode == FormulaMode.PlusL)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "PlusL",
                    Unit = r.Unit,
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                    Fields = new object[]
                    {
                        new { Key = "extra", Base = 0, Min = 0, Max = 3, Step = 1 },
                        new { Key = "limit", Base = (int?)null, Min = 1, Max = 20, Step = 1 },
                    },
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

        var scales = new object[ChargesConfig.ScaleGroups.Count];
        for (int i = 0; i < ChargesConfig.ScaleGroups.Count; i++)
        {
            var g = ChargesConfig.ScaleGroups[i];
            scales[i] = new
            {
                Stat = g.Stat,
                RowCount = g.RowCount,
                BaseScale = g.BaseScale,
                Base = 100,
                Min = ChargesConfig.MinScalePct,
                Max = ChargesConfig.MaxScalePct,
                Step = 1,
                LabelRu = g.LabelRu,
                LabelEn = g.LabelEn,
            };
        }

        var presets = new object[ChargesConfig.Presets.Count];
        for (int i = 0; i < ChargesConfig.Presets.Count; i++)
        {
            var p = ChargesConfig.Presets[i];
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
            Scales = scales,
            Presets = presets,
            ConflictHalted = IsConflictHalted,
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? overlay;
        IDisposable? sheetReg;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            _lastCommitted = ChargesConfig.Default;
            _lastOverlayRows = [];
            _lastExpectedExprs = new Dictionary<string, string>(StringComparer.Ordinal);
            Volatile.Write(ref _activeFlag, 0);
            Volatile.Write(ref _conflictHalted, 0);
            overlay = _overlayHandle;
            _overlayHandle = null;
            sheetReg = _sheetRegistration;
            _sheetRegistration = null;
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try { overlay?.Dispose(); }
        catch (Exception ex) { _log($"[v14-charges] overlay dispose warning: {ex.Message}"); }

        try
        {
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(ChargesConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-charges] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachCharges(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    static readonly PropertyInfo? s_fxPerRowsProp = typeof(GameData.Snapshot).GetProperty("FxPerRows");
    static readonly MethodInfo? s_addOverlayMethod = typeof(ChargeEffects)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .FirstOrDefault(m => m.Name == nameof(ChargeEffects.AddOverlay) && m.GetParameters().Length == 3);
    static readonly Type? s_fxPerRowType = s_addOverlayMethod?.GetParameters()[1].ParameterType.GetGenericArguments().FirstOrDefault();
    static readonly ConstructorInfo? s_fxPerRowCtor = s_fxPerRowType?.GetConstructor([typeof(string), typeof(int), typeof(string), typeof(double), typeof(string)]);

    internal static IReadOnlyList<ChargePerRowSnapshot> ReadFxPerRowsFromGameData()
    {
        var snap = GameData.Current;
        if (snap is null || s_fxPerRowsProp?.GetValue(snap) is not IEnumerable seq)
            return [];

        var list = new List<ChargePerRowSnapshot>();
        PropertyInfo? pStat = null, pOrd = null, pTarget = null, pScale = null, pPer = null;
        foreach (object? item in seq)
        {
            if (item is null) continue;
            if (pStat is null)
            {
                var t = item.GetType();
                pStat = t.GetProperty("Stat");
                pOrd = t.GetProperty("Ord");
                pTarget = t.GetProperty("Target");
                pScale = t.GetProperty("Scale");
                pPer = t.GetProperty("Per");
                if (pStat is null || pOrd is null || pTarget is null || pScale is null || pPer is null)
                    return [];
            }

            if (pStat.GetValue(item) is string stat
                && pOrd!.GetValue(item) is int ord
                && pTarget!.GetValue(item) is string target
                && pScale!.GetValue(item) is double scale
                && pPer!.GetValue(item) is string per)
            {
                list.Add(new ChargePerRowSnapshot(stat, ord, target, scale, per));
            }
        }
        return list;
    }

    static IDisposable AddChargeEffectsOverlayReflection(string owner, IReadOnlyList<ChargePerRowSnapshot> rows)
    {
        if (s_addOverlayMethod is null || s_fxPerRowType is null || s_fxPerRowCtor is null)
            throw new InvalidOperationException("ChargeEffects.AddOverlay reflection binding is unavailable.");

        Array typedArray = Array.CreateInstance(s_fxPerRowType, rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            object instance = s_fxPerRowCtor.Invoke([r.Stat, r.Ord, r.Target, r.Scale, r.Per]);
            typedArray.SetValue(instance, i);
        }

        try
        {
            if (s_addOverlayMethod.Invoke(null, [owner, typedArray, false]) is IDisposable handle)
                return handle;
            throw new InvalidOperationException("ChargeEffects.AddOverlay did not return a disposable handle.");
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }
    }

    sealed class ActivationHandle(ChargesEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
