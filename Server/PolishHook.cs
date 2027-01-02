namespace BalanceStudio;

/// <summary>One static delegate slot. An outside wrapper may retain a detached node, which then only forwards.</summary>
internal sealed class PolishHook<TDelegate, TState>(
    Func<TDelegate?> read, Action<TDelegate?> write, Func<PolishHook<TDelegate, TState>.Node, TDelegate> bind)
    where TDelegate : Delegate where TState : class
{
    internal static readonly object Gate = new();
    Node? _node;
    TDelegate? _installed;

    internal sealed class Node(TDelegate? previous, TState state)
    {
        TState? _state = state;
        int _detached;
        internal TDelegate? Previous { get; } = previous;
        internal TState? Active => Volatile.Read(ref _detached) != 0 ? null : Volatile.Read(ref _state);
        internal void Update(TState next) => Volatile.Write(ref _state, next);
        internal void Detach()
        {
            Volatile.Write(ref _detached, 1);
            Volatile.Write(ref _state, null);
        }
    }

    void Install(TDelegate? previous, TState state)
    {
        var next = new Node(previous, state);
        var hook = bind(next);
        write(hook);
        _node?.Detach();
        _node = next;
        _installed = hook;
    }

    internal void Set(TState? cfg)
    {
        lock (Gate)
        {
            if (cfg is not null)
            {
                if (_node is null) Install(read(), cfg);
                else if (!Equals(_node.Active, cfg))
                {
                    // Skill and passive caches invalidate on delegate changes. Never displace a later owner.
                    if (ReferenceEquals(read(), _installed)) Install(_node.Previous, cfg);
                    else _node.Update(cfg);
                }
                return;
            }
            if (_node is null) return;
            _node.Detach();
            if (ReferenceEquals(read(), _installed)) write(_node.Previous);
            _node = null;
            _installed = null;
        }
    }

    // Earlier Studio layers can change independently while the outer hook is live.
    internal TDelegate? InnerHook
    {
        get
        {
            lock (Gate)
            {
                var current = read();
                return _node is not null && ReferenceEquals(current, _installed) ? _node.Previous : current;
            }
        }
        set
        {
            lock (Gate)
            {
                if (_node?.Active is { } state && ReferenceEquals(read(), _installed)) Install(value, state);
                else write(value);
            }
        }
    }
}
