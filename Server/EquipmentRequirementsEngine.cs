using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class EquipmentRequirementsEngine : IDisposable
{
    // The server computes the maximum of the gear and socketed gem requirements.
    // Virtual*ForRequirements is character-wide, so an equipment-only waiver cannot
    // safely use it. Leave the attribute, gem, hand and ring policies untouched.
    readonly BalanceStudioState _state;
    readonly string _owner;
    readonly Action<string> _log;
    readonly Lock _gate = new();
    IDisposable? _equipmentRevision;
    Link? _current;
    bool _disposed;

    // A later mod may wrap our delegate. Each link keeps its own predecessor and
    // becomes a permanent pass-through when detached, even after a later enable.
    sealed class Link(Func<Item, int> previous)
    {
        internal readonly Func<Item, int> Previous = previous;
        internal volatile bool Active = true;
        internal int Resolve(Item item) => Active && Eligible(item) ? 0 : Previous(item);
    }
    Func<Item, int>? _wrapper;

    internal EquipmentRequirementsEngine(BalanceStudioState state, string owner, Action<string> log)
    {
        _state = state;
        _owner = owner;
        _log = log;
        _state.AutomationChanged += Sync;
        Sync();
    }

    internal static bool Eligible(Item item)
    {
        if (item.RequiredLevel.HasValue || item.MercenaryLocked || item.Stolen
            || (item.HeaderFlags & (Item.TradeLockedHeaderFlag | Item.MercenaryLockedHeaderFlag)) != 0
            || item.Components.Contains("SkillGem") || item.Components.Contains("Quest")
            || Program.Items?.ByHash(item.TypeHash) is not { Supported: true, Quest: null } type)
            return false;
        return type.Class is "Body Armour" or "Helmet" or "Gloves" or "Boots" or "Belt"
            or "Ring" or "Amulet" or "Shield" or "Quiver"
            || PlayerInventories.Accepts(PlayerInventories.Weapon1, type.Class);
    }

    internal void Sync()
    {
        bool conflict = Program.ServerMods.IsLoaded("qol");
        lock (_gate)
        {
            if (_disposed) return;
            bool enabled = _state.Current.EffectiveAutomation.NoLevelReq && !conflict;
            if (enabled == (_current is not null)) return;
            if (enabled)
            {
                if (Item.LevelRequirementOf is not { } previous)
                {
                    _log("[requirements] NoLevelReq unavailable without the native level rule.");
                    return;
                }
                _current = new Link(previous);
                Item.LevelRequirementOf = _wrapper = _current.Resolve;
                // The native equipment cache keys on this revision, not on
                // LevelRequirementOf. Invalidate it without changing either hand rule.
                _equipmentRevision = GameEvents.EquipmentHandRules.Add(_owner, static rules => rules);
            }
            else Detach();
        }
        Refresh();
    }

    void Detach()
    {
        if (_current is not { } link) return;
        link.Active = false;
        if (ReferenceEquals(Item.LevelRequirementOf, _wrapper))
            Item.LevelRequirementOf = link.Previous;
        _wrapper = null;
        _current = null;
        _equipmentRevision?.Dispose();
        _equipmentRevision = null;
    }

    // An under-level item stays in its slot. Core qualification disables it until
    // the requirements are met again and reconciles its granted skills.
    void Refresh() => PlayerRuleRefresh.Online(static player =>
    {
        Game.InvalidatePlayerStatSources(player);
        return Game.SendEquipment(player, Game.ItemsOf(player), refreshCosmetics: false);
    }, _log);

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.AutomationChanged -= Sync;
            if (_current is null) return;
            Detach();
        }
        Refresh();
    }
}
