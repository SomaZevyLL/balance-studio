namespace BalanceStudio;

internal sealed class ItemRulesEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly string _owner;
    readonly FormulaLabEngine _formulas;
    readonly UniqueCatalog _uniques;
    readonly Action<string> _log;
    readonly JewelLimitScope _jewels = new(LimitSettings.Default);
    internal readonly FoulbornOverlays Mutations;
    ClassAffixOverlay? _affixes;
    StandingBonuses? _bonuses;
    volatile ItemRulesConfig _current = ItemRulesConfig.Default;
    bool _disposed;
    string? _error;

    internal ItemRulesEngine(BalanceStudioState state, string owner, FormulaLabEngine formulas, UniqueCatalog uniques, Action<string> log)
    {
        (_state, _owner, _formulas, _uniques, _log) = (state, owner, formulas, uniques, log);
        Mutations = new(owner, uniques);
        lock (state.SaveLock)
        {
            state.ItemRulesRuntime = this;
            try { Change(state.Current.EffectiveItemRules, static () => { }); }
            catch (Exception ex)
            {
                _error = ex is InvalidDataException ? ex.Message : "rules_unavailable";
                _log($"[item-rules] settings inactive ({_error})");
            }
        }
    }

    readonly Lazy<string[]> _ascendancies = new(() => new AscendancyCatalog().Definitions
        .Select(a => a.Identity.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
    internal string[] Ascendancies => _ascendancies.Value;
    internal ItemRulesConfig Active => _current;
    internal string? Diagnostic => _error ?? (_jewels.Lost ? "jewel_owner" : Mutations.Lost ? "foulborn_owner"
        : _affixes is { Owned: false } ? "affix_owner" : null);

    internal void Validate(ItemRulesConfig next)
    {
        if (_disposed) throw new InvalidDataException("rules_unavailable");
        if ((next.Affixes || next.Caps || next.Attributes || next.Standing || next.Foulborn)
            && Program.ServerMods.IsLoaded("itemforge")) throw new InvalidDataException("itemforge_owner");
        if (next.Anywhere && Program.ServerMods.IsLoaded("excitingitems")) throw new InvalidDataException("pool_owner");
        if (next.Affixes && _affixes is { Owned: false }) throw new InvalidDataException("affix_owner");
        if (next.Classes.Length > 0 && next.Classes.Any(c => !Program.Items.All.Any(t => t.Class == c.ItemClass && t.Supported)))
            throw new InvalidDataException("affix_input");
        if (next.Jewels.Length > 0 && next.Jewels.Any(j => !JewelLimitScope.Defaults().ContainsKey(j.Key)))
            throw new InvalidDataException("jewel_input");
        if (next.Bonuses.Any(b => b.Ascendancy.Length != 0 && !Ascendancies.Contains(b.Ascendancy)))
            throw new InvalidDataException("bonus_input");
        if (next.Exceptions.Any(name => !_uniques.All.Any(d => UniqueCatalog.NameKey(d.Name) == UniqueCatalog.NameKey(name))))
            throw new InvalidDataException("pool_input");
        Mutations.Validate(next.Edits, checkOwnership: next.Foulborn);
    }

    // All writers (HTTP, presets and revisions) enter here under the same state lock.
    internal void Change(ItemRulesConfig next, Action save)
    {
        Validate(next);
        var previous = _current;
        _jewels.Change(next.Caps ? next.Jewels : [], () =>
        {
            try
            {
                Configure(previous, next);
                save();
                _current = next;
                _error = null;
            }
            catch
            {
                try { Configure(next, previous); }
                catch (Exception ex)
                {
                    _error = "rules_unavailable";
                    _log($"[item-rules] rollback failed ({ex.GetType().Name})");
                }
                throw;
            }
        });
        if (previous.Attributes || previous.Standing || next.Attributes || next.Standing)
            PlayerRuleRefresh.Online(p => PlayerRuleRefresh.Stats(p), _log);
    }

    void Configure(ItemRulesConfig from, ItemRulesConfig to)
    {
        var rates = to.Attributes ? to.Rates : AttributeRates.Stock;
        if ((from.Attributes ? from.Rates : AttributeRates.Stock) != rates && !_formulas.SetAttributes(rates))
            throw new InvalidDataException("attribute_owner");
        if (to.Foulborn || from.Foulborn) Mutations.Apply(to.Foulborn ? to.Edits : []);
        if (from.Affixes != to.Affixes || (to.Affixes && !from.Classes.SequenceEqual(to.Classes)))
        {
            _affixes?.Dispose();
            _affixes = to.Affixes ? new ClassAffixOverlay(_owner, to.Classes) : null;
        }
        if (from.Standing != to.Standing || (to.Standing && !from.Bonuses.SequenceEqual(to.Bonuses)))
        {
            _bonuses?.Dispose();
            _bonuses = to.Standing ? new StandingBonuses(_owner, to.Bonuses) : null;
        }
    }

    public void Dispose()
    {
        lock (_state.SaveLock)
        {
            if (_disposed) return;
            _disposed = true;
            if (ReferenceEquals(_state.ItemRulesRuntime, this)) _state.ItemRulesRuntime = null;
            var old = _current;
            _current = ItemRulesConfig.Default;
            _bonuses?.Dispose();
            _affixes?.Dispose();
            _jewels.Dispose();
            Mutations.Dispose();
            if (old.Attributes) _formulas.SetAttributes(AttributeRates.Stock);
            if (old.Attributes || old.Standing) PlayerRuleRefresh.Online(p => PlayerRuleRefresh.Stats(p), _log);
        }
    }
}
