using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-10 Flasks and tinctures runtime engine:
/// - Registers the 11 flask/tincture <c>fx_quantities</c> rows as a sheet in <see cref="FormulaLabEngine"/>;
/// - Enforces <c>scaledCost &lt;= scaledMax</c> across all supported flask pairs (or rejects worsening
///   combinations when catalog coverage is incomplete) before publishing any override;
/// - Zero-allocation disabled path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class FlasksEngine : IDisposable
{
    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly Func<(IReadOnlyList<(int Cost, int Max)> Pairs, bool Complete)> _pairProvider;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    long _activationGen;
    int _activeFlag;
    int _disposed;

    public FlasksEngine(
        FormulaLabEngine formulaLab,
        Action<string> log,
        Func<(IReadOnlyList<(int Cost, int Max)> Pairs, bool Complete)>? pairProvider = null)
    {
        _formulaLab = formulaLab;
        _log = log;
        _pairProvider = pairProvider ?? FlasksConfig.ReadDefaultSupportedPairs;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FlasksEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(FlasksConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-flasks] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachFlasks(this);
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
        Slug = FlasksConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1410",
        TitleRu = "Флаконы и настойки",
        TitleEn = "Flasks and tinctures",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Flasks",
        DefaultConfig = static () => FlasksConfig.DefaultJsonElement,
        Validate = (el, strict) => FlasksConfig.ValidateWithPairs(el, strict, _pairProvider),
        IsActive = el => FlasksConfig.TryParse(el, strict: false, _pairProvider, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildFlasksMetaFromContext(ctx, snap, this),
        DescribeChange = el => FlasksConfig.TryParse(el, strict: false, _pairProvider, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = el => FlasksConfig.TryParse(el, strict: false, _pairProvider, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FlasksEngine));
        if (!FlasksConfig.TryParse(config, strict: true, _pairProvider, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid flasks configuration.");

        if (parsed.HasActiveEffect)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!FlasksConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown flask formula '{id}'.");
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
        if (IsDisposed) throw new ObjectDisposedException(nameof(FlasksEngine));
        var cfg = prepared as FlasksConfig ?? FlasksConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(FlasksEngine));

            FormulaApplyResult res = cfg.HasActiveEffect
                ? _formulaLab.ApplySheetValues(FlasksConfig.SectionSlug, cfg.ToJsonElementValues())
                : _formulaLab.ClearSheet(FlasksConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish flasks formulas.");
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
                _formulaLab.ClearSheet(FlasksConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[FlasksConfig.Rows.Count];
        for (int i = 0; i < FlasksConfig.Rows.Count; i++)
        {
            var r = FlasksConfig.Rows[i];
            string group = FlasksConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "cost";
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

        var presets = new object[FlasksConfig.Presets.Count];
        for (int i = 0; i < FlasksConfig.Presets.Count; i++)
        {
            var p = FlasksConfig.Presets[i];
            presets[i] = new
            {
                Id = p.Id,
                TitleRu = p.TitleRu,
                TitleEn = p.TitleEn,
                Values = p.Values,
            };
        }

        var (pairs, complete) = _pairProvider();
        var supportedPairs = new object[pairs.Count];
        for (int i = 0; i < pairs.Count; i++)
            supportedPairs[i] = new { Cost = pairs[i].Cost, Max = pairs[i].Max };

        return new
        {
            Rows = rows,
            Presets = presets,
            SupportedPairs = supportedPairs,
            CoverageComplete = complete,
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
                _formulaLab.ClearSheet(FlasksConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-flasks] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachFlasks(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(FlasksEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
