using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-17 Forbidden Sanctum formula engine.
/// Registers the 13 Sanctum <c>fx_quantities</c> rows as a sheet in <see cref="FormulaLabEngine"/>
/// (strict §F templates, zero duplicate formula ownership, never touches <c>currency_exchange_gold_fee</c>)
/// and manages atomic publish / rollback / idempotent <see cref="Dispose"/> under <see cref="V14Engine"/>.
/// </summary>
public sealed class SanctumEngine : IDisposable
{
    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    long _activationGen;
    int _disposed;

    public SanctumEngine(FormulaLabEngine formulaLab, Action<string> log)
    {
        _formulaLab = formulaLab;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SanctumEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(SanctumConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-sanctum] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachSanctum(this);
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
        Slug = SanctumConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1417",
        TitleRu = "Святилище",
        TitleEn = "Sanctum",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Sanctum",
        DefaultConfig = static () => SanctumConfig.DefaultJsonElement,
        Validate = SanctumConfig.Validate,
        IsActive = static el => SanctumConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildSanctumMetaFromContext(ctx, snap, this),
        DescribeChange = static el => SanctumConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => SanctumConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SanctumEngine));
        if (!SanctumConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid Sanctum configuration.");

        if (parsed.HasActiveEffect)
        {
            var map = parsed.ToJsonElementValues();
            foreach (var (id, rawVal) in map)
            {
                if (!SanctumConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown Sanctum formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;
                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SanctumEngine));
        var cfg = prepared as SanctumConfig ?? SanctumConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(SanctumEngine));

            FormulaApplyResult res = cfg.HasActiveEffect
                ? _formulaLab.ApplySheetValues(SanctumConfig.SectionSlug, cfg.ToJsonElementValues())
                : _formulaLab.ClearSheet(SanctumConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish Sanctum formulas.");
            }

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
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(SanctumConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var rows = new object[SanctumConfig.Rows.Count];
        for (int i = 0; i < SanctumConfig.Rows.Count; i++)
        {
            var r = SanctumConfig.Rows[i];
            string group = SanctumConfig.GroupById.TryGetValue(r.Id, out string? g) ? g : "primary";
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

        var presets = new object[SanctumConfig.Presets.Count];
        for (int i = 0; i < SanctumConfig.Presets.Count; i++)
        {
            var p = SanctumConfig.Presets[i];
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
            WalletDefaults = new
            {
                MinorBoonCost = SanctumConfig.DefaultMinorBoonCost,
                MajorBoonCost = SanctumConfig.DefaultMajorBoonCost,
                MinMerchantPrice = SanctumConfig.MinMerchantPrice,
                AureusCapacity = SanctumConfig.DefaultAureusCapacity,
            },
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
                _formulaLab.ClearSheet(SanctumConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-sanctum] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachSanctum(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(SanctumEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
