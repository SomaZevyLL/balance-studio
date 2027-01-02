using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record MercenarySlotOption(byte Row, string Label);

/// <summary>
/// V14-39 Mercenaries of Trarthus runtime engine.
/// Subscribes to the 5 mercenary/encounter events strictly when enabled with at least one active setting,
/// publishes wager/refund templates through <see cref="FormulaLabEngine"/> with explicit
/// <see cref="Formula.ValidateSyntax"/> and decimal/double <see cref="Formula.Compile"/> checks,
/// tracks observed <c>equipmentRow</c> values and session counters in memory, and guarantees idempotent <see cref="Dispose"/>.
/// </summary>
public sealed partial class MercenaryEngine : IDisposable
{
    static readonly string[] WagerCostFullNames = ["code", "base_cost", "infamous", "wager_pct"];
    static readonly string[] WagerRefundFullNames = ["code", "wager", "bonus_pct"];

    readonly FormulaLabEngine _formulaLab;
    readonly Action<string> _log;
    readonly object _gate = new();
    readonly ConcurrentDictionary<byte, byte> _observedSlots = new();

    MercenaryConfig? _activeConfig;
    ImmutableHashSet<byte> _activeUniqueRows = ImmutableHashSet<byte>.Empty;

    IDisposable? _encounterSpawnSub;
    IDisposable? _companionRulesSub;
    IDisposable? _companionEquipSub;
    IDisposable? _spawnedSub;
    IDisposable? _duelResolvedSub;
    IDisposable? _nobleBloodSub;
    IDisposable? _sheetRegistration;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _encounters;
    int _wins;
    int _losses;
    int _disposed;

    public MercenaryEngine(FormulaLabEngine formulaLab, Action<string> log)
    {
        _formulaLab = formulaLab;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activeConfig) is not null;
    public int Encounters => Volatile.Read(ref _encounters);
    public int Wins => Volatile.Read(ref _wins);
    public int Losses => Volatile.Read(ref _losses);

    public bool HasAnySubscription
    {
        get
        {
            lock (_gate)
            {
                return _encounterSpawnSub is not null
                    || _companionRulesSub is not null
                    || _companionEquipSub is not null
                    || _spawnedSub is not null
                    || _duelResolvedSub is not null || _nobleBloodSub is not null;
            }
        }
    }

    public bool IsSubscribedAll
    {
        get
        {
            lock (_gate)
            {
                return _encounterSpawnSub is not null
                    && _companionRulesSub is not null
                    && _companionEquipSub is not null
                    && _spawnedSub is not null
                    && _duelResolvedSub is not null;
            }
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(MercenaryEngine));
        _ownerId = v14Engine.OwnerId;

        IDisposable sheetReg = _formulaLab.RegisterSheet(MercenaryConfig.SheetSpec);
        try
        {
            _exileCommand = GameEvents.Command(_ownerId, "bs_merc", "/bs_merc status | exile [replace <mask>] | confirm", ExileCommand);
            var v14Reg = v14Engine.Register(CreateDescriptor());
            lock (_gate)
            {
                _sheetRegistration = sheetReg;
                _v14Registration = v14Reg;
                _attachedV14 = v14Engine;
            }
            v14Engine.AttachMercenary(this);
            return v14Reg;
        }
        catch
        {
            DisposeOne(ref _exileCommand);
            try { sheetReg.Dispose(); } catch { }
            throw;
        }
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = MercenaryConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1439",
        TitleRu = "Наёмники Трартуса",
        TitleEn = "Mercenaries of Trarthus",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Mercenary",
        DefaultConfig = static () => MercenaryConfig.DefaultJsonElement,
        Validate = ValidateSection,
        IsActive = static el => MercenaryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildMercenaryMetaFromContext(ctx, snap, this),
        HasGuestChanges = static el => MercenaryConfig.TryParse(el, false, out var cfg, out _, out _, out _)
            && (cfg with { ExileDuel = false, CampaignLevelGate = null }).HasActiveEffect,
        DescribeChange = static el => MercenaryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => MercenaryConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    V14ValidationResult ValidateSection(JsonElement raw, bool strict)
    {
        if (!MercenaryConfig.TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid Mercenaries configuration.");

        if (strict)
        {
            foreach (byte row in cfg.UniqueRows)
            {
                if (!_observedSlots.ContainsKey(row))
                    return V14ValidationResult.Fail(422, "range", $"Equipment slot {row} has not been observed in this session.");
            }
        }

        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        _ = ownerId;
        if (IsDisposed) throw new ObjectDisposedException(nameof(MercenaryEngine));
        if (!MercenaryConfig.TryParse(config, strict: true, out var cfg, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid Mercenaries configuration.");

        foreach (byte row in cfg.UniqueRows)
        {
            if (!_observedSlots.ContainsKey(row))
                throw new V14StatusException(422, "range", $"Equipment slot {row} has not been observed in this session.");
        }

        if (cfg.HasActiveEffect && cfg.Values.Count > 0)
        {
            var valuesMap = cfg.ToJsonElementValues();
            foreach (var (id, rawVal) in valuesMap)
            {
                if (!MercenaryConfig.ById.TryGetValue(id, out var spec))
                    throw new ArgumentException($"Unknown mercenary formula '{id}'.");
                if (!FormulaTemplateEngine.TryBuildExpression(spec, rawVal, strict: true, out string? expr, out bool isNeutral, out _, out _, out string? exprErr))
                    throw new ArgumentException(exprErr ?? $"Invalid parameter for '{id}'.");
                if (isNeutral || expr is null) continue;

                // Explicitly verify syntax and both double & decimal compilation against the full runtime signature.
                string[] fullNames = id == MercenaryConfig.WagerCostFormulaId ? WagerCostFullNames : WagerRefundFullNames;
                try
                {
                    Formula.ValidateSyntax(expr, id);
                    _ = Formula.Compile(expr, fullNames, inDoubles: true);
                    _ = Formula.Compile(expr, fullNames, inDoubles: false);
                }
                catch (Exception ex)
                {
                    throw new ArgumentException($"Formula compilation failed for '{id}': {ex.Message}");
                }

                if (!FormulaTemplateEngine.TryGetFixedNames(id, spec.Mode, out var fixedNames, out string? namesErr))
                    throw new ArgumentException(namesErr ?? $"Invalid parameter names for '{id}'.");
                if (!FormulaTemplateEngine.ValidateAndCompile(id, spec.Mode, expr, fixedNames, out _, out _, out string? compErr))
                    throw new ArgumentException(compErr ?? $"Formula verification failed for '{id}'.");
            }
        }

        return cfg;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(MercenaryEngine));
        var cfg = prepared as MercenaryConfig ?? MercenaryConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(MercenaryEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            var prevCfg = _activeConfig;
            var prevRows = _activeUniqueRows;
            bool formulaChanged = false;

            try
            {
                FormulaApplyResult fRes = cfg.HasActiveEffect && cfg.Values.Count > 0
                    ? _formulaLab.ApplySheetValues(MercenaryConfig.SectionSlug, cfg.ToJsonElementValues())
                    : _formulaLab.ClearSheet(MercenaryConfig.SectionSlug);

                if (!fRes.Ok)
                {
                    if (fRes.Status == 409) throw new InvalidOperationException(fRes.Error ?? "Mercenary formula conflict.");
                    if (fRes.Status == 422) throw new ArgumentException(fRes.Error ?? "Mercenary formula parameter rejected.");
                    throw new IOException(fRes.Error ?? "Could not publish mercenary formulas.");
                }
                formulaChanged = true;

                if (cfg.HasActiveEffect)
                {
                    Volatile.Write(ref _activeConfig, cfg);
                    _activeUniqueRows = cfg.UniqueRows.Length == 0
                        ? ImmutableHashSet<byte>.Empty
                        : cfg.UniqueRows.ToImmutableHashSet();
                    EnsureSubscriptionsLocked();
                    if (!cfg.ExileDuel) _choices.Clear();
                }
                else
                {
                    Volatile.Write(ref _activeConfig, null);
                    _activeUniqueRows = ImmutableHashSet<byte>.Empty;
                    DisposeSubscriptionsLocked();
                }
            }
            catch
            {
                Volatile.Write(ref _activeConfig, prevCfg);
                _activeUniqueRows = prevRows;
                if (prevCfg is null)
                {
                    DisposeSubscriptionsLocked();
                }
                else
                {
                    try { EnsureSubscriptionsLocked(); }
                    catch (Exception rbEx) { _log($"[v14-mercenaries] rollback resubscribe warning: {rbEx.Message}"); }
                }

                if (formulaChanged && !_formulaLab.IsDisposed)
                {
                    try
                    {
                        if (prevCfg is not null && prevCfg.Values.Count > 0)
                            _formulaLab.ApplySheetValues(MercenaryConfig.SectionSlug, prevCfg.ToJsonElementValues());
                        else
                            _formulaLab.ClearSheet(MercenaryConfig.SectionSlug);
                    }
                    catch (Exception rbEx)
                    {
                        _log($"[v14-mercenaries] rollback formula restore warning: {rbEx.Message}");
                    }
                }
                throw;
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    internal static Dictionary<uint, int> RemoveNoblePenalty(Player player, Dictionary<uint, int> sources)
    {
        const uint key = Stat.PermanenetMercenaryDamagePlusPctFinalAndMinionDamagePlusPctFinalFromLuminary;
        if (sources.TryGetValue(key, out int value) && value < 0) sources[key] = 0;
        return sources;
    }

    // Apply the correction once to the owner. Luminary projects the level-scaled values to the companion.
    void SetNobleBloodLocked(bool enabled)
    {
        if (enabled == (_nobleBloodSub is not null)) return;
        if (enabled) _nobleBloodSub = GameEvents.PlayerStatSources.Add(_ownerId, RemoveNoblePenalty);
        else DisposeOne(ref _nobleBloodSub);
        PlayerRuleRefresh.Online(static player => PlayerRuleRefresh.Stats(player), _log);
    }

    void EnsureSubscriptionsLocked()
    {
        _encounterSpawnSub ??= GameEvents.EncounterSpawn.Add(_ownerId, AdjustEncounterSpawn);
        _companionRulesSub ??= GameEvents.CompanionRules.Add(_ownerId, ApplyCompanionRules);
        _companionEquipSub ??= GameEvents.CompanionEquip.Add(_ownerId, ApplyCompanionEquip);
        _spawnedSub ??= GameEvents.MercenaryEncounterSpawned.Add(_ownerId, OnMercenarySpawned);
        _duelResolvedSub ??= GameEvents.MercenaryDuelResolved.Add(_ownerId, OnMercenaryDuelResolved);
        SetNobleBloodLocked(_activeConfig?.RemoveNobleBloodPenalty == true);
    }

    void DisposeSubscriptionsLocked()
    {
        _choices.Clear();
        SetNobleBloodLocked(false);
        DisposeOne(ref _encounterSpawnSub);
        DisposeOne(ref _companionRulesSub);
        DisposeOne(ref _companionEquipSub);
        DisposeOne(ref _spawnedSub);
        DisposeOne(ref _duelResolvedSub);
    }

    static void DisposeOne(ref IDisposable? sub)
    {
        var taken = Interlocked.Exchange(ref sub, null);
        if (taken is null) return;
        try { taken.Dispose(); } catch { }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen) return;
            Volatile.Write(ref _activeConfig, null);
            _activeUniqueRows = ImmutableHashSet<byte>.Empty;
            DisposeSubscriptionsLocked();
            if (!_formulaLab.IsDisposed)
            {
                try { _formulaLab.ClearSheet(MercenaryConfig.SectionSlug); }
                catch (Exception ex) { _log($"[v14-mercenaries] clear sheet failed: {ex.Message}"); }
            }
        }
    }

    internal void ObserveSlot(byte equipmentRow) => _observedSlots.TryAdd(equipmentRow, 1);

    internal void AdjustEncounterSpawn(EncounterSpawnRequest req)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null)
            return;
        if (!string.Equals(req.Kind, "mercenary", StringComparison.Ordinal))
            return;
        if (!ApplyCampaignGate(req, cfg.CampaignLevelGate)) return;
        if (cfg.ExileDuel && !ExileConflict && HasRoster(req.Player))
            ExcludeActive(req, GameEvents.GetMercenaryExiledAttributes(req.Player));
        if (cfg.Chance is int chance) req.Chance = chance;
    }

    // Only relax the core's +10 campaign refusal. Leave explicit denials, maps and zero-chance areas alone.
    static bool ApplyCampaignGate(EncounterSpawnRequest req, int? gate)
    {
        if (req.Force || req.Vetoed) return false;
        if (gate is null or MercenaryConfig.VanillaLevelGate
            || ServerLevels.IsMapArea(req.AreaId) || Game.MapDevices?.IsMapArea(req.AreaHash) == true)
            return req.BaselineAllowed && req.Allowed;
        int excess = req.Player.Pools.Level - req.Level;
        if (req.BaselineAllowed)
        {
            if (!req.Allowed) return false;
            if (gate >= MercenaryConfig.VanillaLevelGate || excess <= gate) return true;
            req.Allowed = false;
            req.Chance = 0;
            return false;
        }
        if (req.Allowed || excess <= MercenaryConfig.VanillaLevelGate
            || gate < MercenaryConfig.NoLevelGate && excess > gate) return false;
        int chance = LeagueChances.Current.ChanceOf(req.AreaId, LeagueChances.Mercenaries,
            alternate: Program.LeagueFor(req.Player).HardMode).Chance;
        if (chance <= 0) return false;
        req.Allowed = true;
        req.Chance = Math.Max(req.Chance, chance);
        return true;
    }

    internal void ApplyCompanionRules(CompanionRuleCheck check)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || !cfg.Permanent)
            return;
        check.CanHavePermanentFollower = true;
    }

    internal void ApplyCompanionEquip(CompanionEquipCheck check)
    {
        _observedSlots.TryAdd(check.EquipmentRow, 1);
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || !check.IsPermanent || check.Refusal is not null)
            return;
        if (_activeUniqueRows.Contains(check.EquipmentRow))
            check.AllowUnique = true;
    }

    Task OnMercenarySpawned(Player player, MercenaryEncounterInfo info)
    {
        if (Volatile.Read(ref _activeConfig) is not { } cfg)
            return Task.CompletedTask;
        Interlocked.Increment(ref _encounters);
        return cfg.ExileDuel && !info.IsWarrantCall && !ExileConflict ? AdvanceExiles(player, info) : Task.CompletedTask;
    }

    Task OnMercenaryDuelResolved(MercenaryDuelOutcome outcome)
    {
        if (Volatile.Read(ref _activeConfig) is null)
            return Task.CompletedTask;
        if (outcome.Won)
            Interlocked.Increment(ref _wins);
        else
            Interlocked.Increment(ref _losses);
        return Volatile.Read(ref _activeConfig)?.ExileDuel == true && !ExileConflict
            && outcome.OfferKind == MercenaryEncounterOfferKind.Custom ? ResolveExile(outcome) : Task.CompletedTask;
    }

    public static string LabelForSlot(byte row) => row switch
    {
        PlayerInventories.BodyArmour => "Body Armour",
        PlayerInventories.Weapon1 => "Main Hand",
        PlayerInventories.Offhand1 => "Off Hand",
        PlayerInventories.Helmet => "Helmet",
        PlayerInventories.Amulet => "Amulet",
        PlayerInventories.Ring1 => "Ring 1",
        PlayerInventories.Ring2 => "Ring 2",
        PlayerInventories.Gloves => "Gloves",
        PlayerInventories.Boots => "Boots",
        PlayerInventories.Belt => "Belt",
        _ => $"Slot #{row}",
    };

    public MercenarySlotOption[] GetObservedSlots() =>
        _observedSlots.Keys
            .OrderBy(static b => b)
            .Select(static b => new MercenarySlotOption(b, LabelForSlot(b)))
            .ToArray();

    public object BuildMeta(BalanceSnapshot snap)
    {
        _ = snap;
        var rows = new object[MercenaryConfig.Rows.Count];
        for (int i = 0; i < MercenaryConfig.Rows.Count; i++)
        {
            var r = MercenaryConfig.Rows[i];
            var (min, max) = FormulaTemplateEngine.GetPercentBounds(r.Mode);
            rows[i] = new
            {
                Id = r.Id,
                Mode = r.Mode.ToString(),
                Unit = "%",
                Base = MercenaryConfig.NeutralPct,
                Min = min,
                Max = max,
                Step = 1,
                LabelRu = r.LabelRu,
                LabelEn = r.LabelEn,
            };
        }

        return new
        {
            Slots = GetObservedSlots(),
            Encounters = Volatile.Read(ref _encounters),
            Wins = Volatile.Read(ref _wins),
            Losses = Volatile.Read(ref _losses),
            CompanionScope = "global",
            ExileConflict,
            ExileApi = ExileApiPresent,
            ExileMax = MercenaryConfig.MaxExileDuration,
            Rows = rows,
            Presets = new object[]
            {
                new
                {
                    Id = "default",
                    TitleRu = "Исходный",
                    TitleEn = "Default",
                    Values = new Dictionary<string, int>(),
                },
            },
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        DisposeOne(ref _exileCommand);
        IDisposable? sheetReg;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activeConfig, null);
            _activeUniqueRows = ImmutableHashSet<byte>.Empty;
            DisposeSubscriptionsLocked();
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
                _formulaLab.ClearSheet(MercenaryConfig.SectionSlug);
        }
        catch (Exception ex)
        {
            _log($"[v14-mercenaries] clear sheet on dispose warning: {ex.Message}");
        }

        try { sheetReg?.Dispose(); } catch { }
        v14ToDetach?.DetachMercenary(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(MercenaryEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
