using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-07 Nine ailments and curses runtime engine:
/// - Registers the 19 ailment/curse/impale/withered/corrupted-blood/slowdown <c>fx_quantities</c> rows
///   as a sheet in <see cref="FormulaLabEngine"/> (strict §F templates including Chill and Slow);
/// - Applies server-wide <c>monster_ailment_threshold_scaling</c> via <see cref="SystemSettingsCoordinator"/>
///   under dedicated layer <c>"v14-ailments"</c>;
/// - Validates both parts before publication and atomically compensates formulas if the system layer fails;
/// - Zero-allocation disabled path and idempotent <see cref="Dispose"/> releasing only its own sheet and layer.
/// </summary>
public sealed class AilmentsEngine : IDisposable
{
    public const string SettingsLayerId = "v14-ailments";

    readonly FormulaLabEngine _formulaLab;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    AilmentsConfig _lastCommitted = AilmentsConfig.Default;
    long _activationGen;
    int _activeFlag;
    int _disposed;

    internal Action? BeforeSystemCommitHook { get; set; }

    public AilmentsEngine(
        FormulaLabEngine formulaLab,
        SystemSettingsCoordinator settingsCoordinator,
        Action<string> log)
    {
        _formulaLab = formulaLab;
        _settingsCoordinator = settingsCoordinator;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(AilmentsEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(AilmentsConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-ailments] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachAilments(this);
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
        Slug = AilmentsConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1407",
        TitleRu = "Девять состояний и проклятия",
        TitleEn = "Nine ailments and curses",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Ailments",
        DefaultConfig = static () => AilmentsConfig.DefaultJsonElement,
        Validate = AilmentsConfig.Validate,
        IsActive = static el => AilmentsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildAilmentsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => AilmentsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => AilmentsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(AilmentsEngine));
        if (!AilmentsConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid ailments configuration.");

        if (parsed.HasActiveFormulas)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!AilmentsConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown ailment formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr, spec.PreserveNegativeSign))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
            }
        }

        if (parsed.HasActiveSystem)
        {
            var overrides = parsed.BuildSystemOverrides();
            var nextMap = new Dictionary<string, double>(SystemSettings.Default.Values, StringComparer.OrdinalIgnoreCase);
            foreach (var (k, v) in overrides)
                nextMap[k] = v;

            foreach (var (k, v) in overrides)
            {
                if (!SystemSettings.Validate(k, v, nextMap, out string? sysErr))
                    throw new ArgumentException(sysErr ?? $"System setting '{k}' failed validation.");
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(AilmentsEngine));
        var cfg = prepared as AilmentsConfig ?? AilmentsConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(AilmentsEngine));
            var prev = _lastCommitted;

            // Step 1: Publish or clear §F formula sheet atomically.
            FormulaApplyResult res = cfg.HasActiveFormulas
                ? _formulaLab.ApplySheetValues(AilmentsConfig.SectionSlug, cfg.ToJsonElementValues())
                : _formulaLab.ClearSheet(AilmentsConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish ailment formulas.");
            }

            // Step 2: Apply or clear dedicated SystemSettings layer; compensate Step 1 on any failure.
            try
            {
                BeforeSystemCommitHook?.Invoke();
                if (cfg.HasActiveSystem)
                    _settingsCoordinator.SetLayer(SettingsLayerId, overrides: cfg.BuildSystemOverrides());
                else
                    _settingsCoordinator.ClearLayer(SettingsLayerId);
            }
            catch
            {
                try
                {
                    if (!_formulaLab.IsDisposed)
                    {
                        if (prev.HasActiveFormulas)
                            _formulaLab.ApplySheetValues(AilmentsConfig.SectionSlug, prev.ToJsonElementValues());
                        else
                            _formulaLab.ClearSheet(AilmentsConfig.SectionSlug);
                    }
                }
                catch (Exception rbEx)
                {
                    _log($"[v14-ailments] formula rollback warning after system error: {rbEx.Message}");
                }
                throw;
            }

            _lastCommitted = cfg;
            Volatile.Write(ref _activeFlag, cfg.HasActiveEffect ? 1 : 0);
            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;
            _lastCommitted = AilmentsConfig.Default;
            Volatile.Write(ref _activeFlag, 0);
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(AilmentsConfig.SectionSlug);
            if (!IsDisposed)
                _settingsCoordinator.ClearLayer(SettingsLayerId);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[AilmentsConfig.Rows.Count];
        for (int i = 0; i < AilmentsConfig.Rows.Count; i++)
        {
            var r = AilmentsConfig.Rows[i];
            string group = AilmentsConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "dot";

            if (r.Mode == FormulaMode.L)
            {
                rows[i] = new
                {
                    Id = r.Id,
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

        var presets = new object[AilmentsConfig.Presets.Count];
        for (int i = 0; i < AilmentsConfig.Presets.Count; i++)
        {
            var p = AilmentsConfig.Presets[i];
            presets[i] = new
            {
                Id = p.Id,
                TitleRu = p.TitleRu,
                TitleEn = p.TitleEn,
                Values = p.Values,
            };
        }

        double liveScale = SystemSettings.Default.MonsterAilmentThresholdScaling;
        var systemRows = new object[]
        {
            new
            {
                Key = AilmentsConfig.MonsterThresholdKey,
                Base = AilmentsConfig.DefaultMonsterThresholdScaling,
                Effective = liveScale,
                Min = AilmentsConfig.MinMonsterThresholdScaling,
                Max = AilmentsConfig.MaxMonsterThresholdScaling,
                Step = 0.01,
                Global = true,
                LabelRu = "Порог состояний монстров",
                LabelEn = "Monster ailment threshold",
            },
        };

        return new
        {
            Rows = rows,
            Presets = presets,
            System = systemRows,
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
            _lastCommitted = AilmentsConfig.Default;
            Volatile.Write(ref _activeFlag, 0);
            sheetReg = _sheetRegistration;
            _sheetRegistration = null;
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try
        {
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(AilmentsConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-ailments] clear sheet on dispose warning: {ex.Message}");
        }

        try { _settingsCoordinator.ClearLayer(SettingsLayerId); }
        catch (Exception ex) { _log($"[v14-ailments] coordinator cleanup warning: {ex.Message}"); }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachAilments(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(AilmentsEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
