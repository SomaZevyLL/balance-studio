using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-22 Party play runtime engine:
/// - Registers the 3 party <c>fx_quantities</c> rows as a sheet in <see cref="FormulaLabEngine"/>
///   (<c>party_monster_life_+%</c> mode <c>I</c>, <c>party_item_quantity_factor</c> mode <c>B</c>,
///   and read-only <c>progression_party_xp_share</c> mode <c>R</c>);
/// - Never alters item rarity, unique party factor, or solo play;
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/> releasing only its own sheet.
/// </summary>
public sealed class PartyEngine : IDisposable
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

    public PartyEngine(FormulaLabEngine formulaLab, Action<string> log)
    {
        _formulaLab = formulaLab;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(PartyEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(PartyConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-party] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachParty(this);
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
        Slug = PartyConfig.SectionSlug,
        ParentTab = "difficulty",
        PresetScope = "difficulty",
        TargetKey = "v1422",
        TitleRu = "Групповая игра",
        TitleEn = "Party play",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Party",
        DefaultConfig = static () => PartyConfig.DefaultJsonElement,
        Validate = PartyConfig.Validate,
        IsActive = static el => PartyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildPartyMetaFromContext(ctx, snap, this),
        DescribeChange = static el => PartyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => PartyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(PartyEngine));
        if (!PartyConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid party play configuration.");

        if (parsed.HasActiveEffect)
        {
            var formulaVals = parsed.BuildFormulaValues();
            foreach (var (id, rawVal) in formulaVals)
            {
                if (!PartyConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown party formula '{id}'.");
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
        if (IsDisposed) throw new ObjectDisposedException(nameof(PartyEngine));
        var cfg = prepared as PartyConfig ?? PartyConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(PartyEngine));

            FormulaApplyResult res = cfg.HasActiveEffect
                ? _formulaLab.ApplySheetValues(PartyConfig.SectionSlug, cfg.BuildFormulaValues())
                : _formulaLab.ClearSheet(PartyConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish party play formulas.");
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
                _formulaLab.ClearSheet(PartyConfig.SectionSlug);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        _ = snap;
        var rows = new object[PartyConfig.Rows.Count];
        for (int i = 0; i < PartyConfig.Rows.Count; i++)
        {
            var r = PartyConfig.Rows[i];
            if (r.Mode == FormulaMode.R)
            {
                rows[i] = new
                {
                    Id = r.Id,
                    Mode = "R",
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
                    LabelRu = r.LabelRu,
                    LabelEn = r.LabelEn,
                };
            }
        }

        var presets = new object[PartyConfig.Presets.Count];
        for (int i = 0; i < PartyConfig.Presets.Count; i++)
        {
            var p = PartyConfig.Presets[i];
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
            PartyConstants = new
            {
                NormalLife = 50,
                MagicLife = 60,
                RareLife = 80,
                UniqueLife = 100,
                QtyNormalPct = 23,
                QtyHardModePct = 53,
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
                _formulaLab.ClearSheet(PartyConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-party] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachParty(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(PartyEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
