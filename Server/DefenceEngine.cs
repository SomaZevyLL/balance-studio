using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-06 Defences and critical strikes runtime engine:
/// - Registers the 18 defence/crit/fortification/elusive/hit-recovery/monster-regen <c>fx_quantities</c> rows
///   as a sheet in <see cref="FormulaLabEngine"/> (strict §F templates, <c>evasion_chance_clamped</c> read-only);
/// - Applies server-wide <c>monster_base_crit_chance_permyriad</c> via <see cref="SystemSettingsCoordinator"/>
///   under dedicated layer <c>"v14-guard"</c>;
/// - Validates both parts before publication and atomically compensates formulas if the system layer fails;
/// - Zero-allocation disabled path and idempotent <see cref="Dispose"/> releasing only its own sheet and layer.
/// </summary>
public sealed class DefenceEngine : IDisposable
{
    public const string SettingsLayerId = "v14-guard";

    readonly FormulaLabEngine _formulaLab;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    DefenceConfig _lastCommitted = DefenceConfig.Default;
    long _activationGen;
    int _activeFlag;
    int _disposed;

    internal Action? BeforeSystemCommitHook { get; set; }

    public DefenceEngine(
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
        if (IsDisposed) throw new ObjectDisposedException(nameof(DefenceEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(DefenceConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-guard] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachDefence(this);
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
        Slug = DefenceConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1406",
        TitleRu = "Защита и криты",
        TitleEn = "Defences and critical strikes",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Guard",
        DefaultConfig = static () => DefenceConfig.DefaultJsonElement,
        Validate = DefenceConfig.Validate,
        IsActive = static el => DefenceConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildDefenceMetaFromContext(ctx, snap, this),
        DescribeChange = static el => DefenceConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => DefenceConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(DefenceEngine));
        if (!DefenceConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid defences configuration.");

        if (parsed.HasActiveFormulas)
        {
            foreach (var (id, rawVal) in parsed.Values)
            {
                if (!DefenceConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown defence formula '{id}'.");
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
        if (IsDisposed) throw new ObjectDisposedException(nameof(DefenceEngine));
        var cfg = prepared as DefenceConfig ?? DefenceConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(DefenceEngine));
            var prev = _lastCommitted;

            // Step 1: Publish or clear §F formula sheet atomically.
            FormulaApplyResult res = cfg.HasActiveFormulas
                ? _formulaLab.ApplySheetValues(DefenceConfig.SectionSlug, cfg.Values)
                : _formulaLab.ClearSheet(DefenceConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish defence formulas.");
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
                            _formulaLab.ApplySheetValues(DefenceConfig.SectionSlug, prev.Values);
                        else
                            _formulaLab.ClearSheet(DefenceConfig.SectionSlug);
                    }
                }
                catch (Exception rbEx)
                {
                    _log($"[v14-guard] formula rollback warning after system error: {rbEx.Message}");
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
            _lastCommitted = DefenceConfig.Default;
            Volatile.Write(ref _activeFlag, 0);
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(DefenceConfig.SectionSlug);
            if (!IsDisposed)
                _settingsCoordinator.ClearLayer(SettingsLayerId);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[DefenceConfig.Rows.Count];
        for (int i = 0; i < DefenceConfig.Rows.Count; i++)
        {
            var r = DefenceConfig.Rows[i];
            string group = DefenceConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "primary";

            if (r.Mode == FormulaMode.R)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "R",
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
            else if (r.Mode == FormulaMode.Cap)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "Cap",
                    Unit = "%",
                    Group = group,
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                    Fields = new object[]
                    {
                        new { Key = "shift", Base = 0, Min = -15, Max = 15, Step = 1 },
                        new { Key = "scale", Base = 100, Min = 50, Max = 150, Step = 1 },
                        new { Key = "limit", Base = (int?)null, Min = 1, Max = 90, Step = 1 },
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

        var presets = new object[DefenceConfig.Presets.Count];
        for (int i = 0; i < DefenceConfig.Presets.Count; i++)
        {
            var p = DefenceConfig.Presets[i];
            presets[i] = new
            {
                Id = p.Id,
                TitleRu = p.TitleRu,
                TitleEn = p.TitleEn,
                Values = p.Values,
            };
        }

        int liveCrit = SystemSettings.Default.MonsterBaseCritChancePermyriad;
        var systemRows = new object[]
        {
            new
            {
                Key = DefenceConfig.MonsterBaseCritKey,
                Base = DefenceConfig.DefaultMonsterBaseCritPermyriad,
                Effective = liveCrit,
                Min = DefenceConfig.MinMonsterBaseCritPermyriad,
                Max = DefenceConfig.MaxMonsterBaseCritPermyriad,
                Step = 1,
                Global = true,
                LabelRu = "Базовый крит монстров",
                LabelEn = "Monster base crit",
            },
        };

        return new
        {
            Rows = rows,
            Presets = presets,
            System = systemRows,
            ChainWarnings = new[] { new[] { "critical_damage", "crit_damage_factor" } },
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
            _lastCommitted = DefenceConfig.Default;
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
                _formulaLab.ClearSheet(DefenceConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-guard] clear sheet on dispose warning: {ex.Message}");
        }

        try { _settingsCoordinator.ClearLayer(SettingsLayerId); }
        catch (Exception ex) { _log($"[v14-guard] coordinator cleanup warning: {ex.Message}"); }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachDefence(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(DefenceEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
