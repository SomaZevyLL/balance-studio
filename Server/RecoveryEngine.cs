using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-08 Recovery runtime engine:
/// - Registers the 8 ward/energy-shield/leech/recoup/petrified-blood <c>fx_quantities</c> rows
///   as a sheet in <see cref="FormulaLabEngine"/> (strict §F Delay/P templates, never touches live leech instances);
/// - Zero-allocation disabled path and idempotent <see cref="Dispose"/> releasing only its own sheet.
/// </summary>
public sealed class RecoveryEngine : IDisposable
{
    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    long _activationGen;
    int _activeFlag;
    int _disposed;

    public RecoveryEngine(FormulaLabEngine formulaLab, Action<string> log)
    {
        _formulaLab = formulaLab;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecoveryEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(RecoveryConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-recovery] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachRecovery(this);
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
        Slug = RecoveryConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1408",
        TitleRu = "Восстановление",
        TitleEn = "Recovery",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Recovery",
        DefaultConfig = static () => RecoveryConfig.DefaultJsonElement,
        Validate = RecoveryConfig.Validate,
        IsActive = static el => RecoveryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildRecoveryMetaFromContext(ctx, snap, this),
        DescribeChange = static el => RecoveryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => RecoveryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecoveryEngine));
        if (!RecoveryConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid recovery configuration.");

        if (parsed.HasActiveEffect)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!RecoveryConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown recovery formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr, spec.PreserveNegativeSign))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(RecoveryEngine));
        var cfg = prepared as RecoveryConfig ?? RecoveryConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(RecoveryEngine));

            FormulaApplyResult res = cfg.HasActiveEffect
                ? _formulaLab.ApplySheetValues(RecoveryConfig.SectionSlug, cfg.ToJsonElementValues())
                : _formulaLab.ClearSheet(RecoveryConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish recovery formulas.");
            }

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
            Volatile.Write(ref _activeFlag, 0);
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(RecoveryConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[RecoveryConfig.Rows.Count];
        for (int i = 0; i < RecoveryConfig.Rows.Count; i++)
        {
            var r = RecoveryConfig.Rows[i];
            string group = RecoveryConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "primary";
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

        var presets = new object[RecoveryConfig.Presets.Count];
        for (int i = 0; i < RecoveryConfig.Presets.Count; i++)
        {
            var p = RecoveryConfig.Presets[i];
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
            Presets = presets,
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
                _formulaLab.ClearSheet(RecoveryConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-recovery] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachRecovery(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(RecoveryEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
