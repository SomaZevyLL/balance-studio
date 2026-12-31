using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-20 Sockets and affixes runtime engine:
/// - Applies server-wide rare affix limits and item-class socket caps (21 + 4 keys, with belt locked at 0)
///   through <see cref="SystemSettingsCoordinator"/> under dedicated layer <c>"v14-sockets"</c>;
/// - Publishes the <c>socket_non_white_chance</c> §F <c>C1</c> formula independently through
///   <see cref="FormulaLabEngine"/> when <c>colorPercent != 100</c> (setting <c>colorPercent = 100</c> clears only the formula);
/// - Compensates atomically if either stage fails during activation;
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class SocketsEngine : IDisposable
{
    public const string SettingsLayerId = "v14-sockets";

    readonly FormulaLabEngine _formulaLab;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    volatile SocketsConfig _lastCommitted = SocketsConfig.Default;
    long _activationGen;
    int _activeFlag;
    int _disposed;

    internal Action? BeforeFormulaCommitHook { get; set; }
    internal Action? BeforeSystemCommitHook { get; set; }

    public SocketsEngine(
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
    internal DropSocketsConfig? DropRules => !IsDisposed && _lastCommitted is { HasActiveDrops: true } cfg ? cfg.DropSockets : null;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SocketsEngine));

        IDisposable? sheetReg = null;
        try
        {
            sheetReg = _formulaLab.RegisterSheet(SocketsConfig.SheetSpec);
        }
        catch (Exception ex)
        {
            _log($"[v14-sockets] sheet registration warning: {ex.Message}");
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
            v14Engine.AttachSockets(this);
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
        Slug = SocketsConfig.SectionSlug,
        ParentTab = "crafting",
        PresetScope = "crafting",
        TargetKey = "v1420",
        TitleRu = "Гнёзда и свойства",
        TitleEn = "Sockets and affixes",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Sockets",
        DefaultConfig = static () => SocketsConfig.DefaultJsonElement,
        Validate = SocketsConfig.Validate,
        IsActive = static el => SocketsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildSocketsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => SocketsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => SocketsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SocketsEngine));
        if (!SocketsConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid sockets and affixes configuration.");

        if (parsed.HasActiveFormula)
        {
            var formulaVals = parsed.BuildFormulaValues();
            foreach (var (id, rawVal) in formulaVals)
            {
                var spec = SocketsConfig.ColorFormulaSpec;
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
                if (!SocketsConfig.ByKey.TryGetValue(k, out var rowSpec) || !rowSpec.Writable)
                    throw new ArgumentException($"System setting '{k}' is not writable.");
                if (v < rowSpec.Min || v > rowSpec.Max)
                    throw new ArgumentException($"System setting '{k}' value {v} exceeds allowed bounds [{rowSpec.Min}..{rowSpec.Max}].");
                if (!SystemSettings.Validate(k, v, nextMap, out string? sysErr))
                    throw new ArgumentException(sysErr ?? $"System setting '{k}' failed validation.");
            }
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SocketsEngine));
        var cfg = prepared as SocketsConfig ?? SocketsConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(SocketsEngine));
            var prev = _lastCommitted;

            // Step 1: Publish or clear socket_non_white_chance §F C1 formula atomically.
            BeforeFormulaCommitHook?.Invoke();
            FormulaApplyResult res = cfg.HasActiveFormula
                ? _formulaLab.ApplySheetValues(SocketsConfig.SectionSlug, cfg.BuildFormulaValues())
                : _formulaLab.ClearSheet(SocketsConfig.SectionSlug);

            if (!res.Ok)
            {
                if (res.Status == 409)
                    throw new InvalidOperationException(res.Error ?? "Formula conflict detected.");
                if (res.Status == 422)
                    throw new ArgumentException(res.Error ?? "Formula parameter rejected.");
                throw new IOException(res.Error ?? "Could not publish coloured socket chance formula.");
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
                        if (prev.HasActiveFormula)
                            _formulaLab.ApplySheetValues(SocketsConfig.SectionSlug, prev.BuildFormulaValues());
                        else
                            _formulaLab.ClearSheet(SocketsConfig.SectionSlug);
                    }
                }
                catch (Exception rbEx)
                {
                    _log($"[v14-sockets] formula rollback warning after system error: {rbEx.Message}");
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
            _lastCommitted = SocketsConfig.Default;
            Volatile.Write(ref _activeFlag, 0);
            if (!_formulaLab.IsDisposed)
                _formulaLab.ClearSheet(SocketsConfig.SectionSlug);
            if (!IsDisposed)
                _settingsCoordinator.ClearLayer(SettingsLayerId);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var cfg = SocketsConfig.ReadFromV14(snap.EffectiveV14);
        var sysValues = SystemSettings.Default.Values;
        var rows = new object[SocketsConfig.Rows.Count];

        for (int i = 0; i < SocketsConfig.Rows.Count; i++)
        {
            var r = SocketsConfig.Rows[i];
            int effective;
            if (r.ItemClass is not null && sysValues.ContainsKey(r.Key))
            {
                effective = SystemSettings.Default.SocketMax(r.ItemClass);
            }
            else if (sysValues.TryGetValue(r.Key, out double liveVal) && double.IsFinite(liveVal))
            {
                effective = Math.Clamp((int)Math.Round(liveVal, MidpointRounding.AwayFromZero), 0, SocketLayout.MaximumSockets);
            }
            else
            {
                effective = r.BaseValue;
            }

            rows[i] = new
            {
                Key = r.Key,
                Base = r.BaseValue,
                Effective = effective,
                Min = r.Min,
                Max = r.Max,
                Writable = r.Writable,
                Group = r.Group,
                ItemClass = r.ItemClass,
                LabelRu = r.LabelRu,
                LabelEn = r.LabelEn,
            };
        }

        int effectiveColorPct = cfg.Enabled ? cfg.ColorPercent : SocketsConfig.DefaultColorPercent;

        return new
        {
            Global = true,
            ColorPercent = effectiveColorPct,
            ColorMin = SocketsConfig.MinColorPercent,
            ColorMax = SocketsConfig.MaxColorPercent,
            ColorStep = 1,
            ColorFormulaActive = Quantities.Active(SocketsConfig.ColorFormulaId, _formulaLab.VerificationLeague),
            Rows = rows,
            Presets = new object[]
            {
                new
                {
                    Id = "default",
                    TitleRu = "Исходный",
                    TitleEn = "Default",
                    ColorPercent = SocketsConfig.DefaultColorPercent,
                    Values = new Dictionary<string, int>(StringComparer.Ordinal),
                },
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
            _lastCommitted = SocketsConfig.Default;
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
                _formulaLab.ClearSheet(SocketsConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-sockets] clear sheet on dispose warning: {ex.Message}");
        }

        try { _settingsCoordinator.ClearLayer(SettingsLayerId); }
        catch (Exception ex) { _log($"[v14-sockets] coordinator cleanup warning: {ex.Message}"); }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachSockets(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(SocketsEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
