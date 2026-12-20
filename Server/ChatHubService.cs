using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;
using GameServer.Core.Chat;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public enum ChatModerationAction
{
    Allow = 0,
    HardMute = 1,
    ShadowMute = 2,
}

public sealed record ChatMessageContext(
    string SenderName,
    string? AccountName,
    TypedChannel Channel,
    ushort? ChannelNumber,
    string Text,
    bool HasItems,
    Player? Player,
    string? WhisperTarget = null);

public sealed record ChatMessageVerdict(ChatModerationAction Action, string? Reason = null)
{
    public static readonly ChatMessageVerdict AllowVerdict = new(ChatModerationAction.Allow);
    public static ChatMessageVerdict HardMute(string? reason = null) => new(ChatModerationAction.HardMute, reason);
    public static ChatMessageVerdict ShadowMute(string? reason = null) => new(ChatModerationAction.ShadowMute, reason);
}

public delegate ChatMessageVerdict ChatModerationFilter(ChatMessageContext context);

public sealed record ChatHubStatus(
    bool Enabled,
    bool Running,
    int Port,
    int ConnectedSessions,
    int GlobalChannelUsers,
    int TradeChannelUsers,
    long MessagesRelayed,
    long UptimeSeconds);

/// <summary>
/// In-process TCP ChatWire hub connected via ChatRoutes.Use when enabled.
/// Provides language-merged Global/Trade rooms, auto-join on area entry and on say,
/// resilient session re-registration, a zero-overhead moderation filter contract,
/// and Salsa20-safe system broadcast helpers with native item links.
/// </summary>
public sealed class ChatHubService : IDisposable
{
    const int RateBurst = 5;
    const int MaxFrameQueue = 256;
    const int MaxBroadcastQueue = 256;
    const byte AutoJoinGlobalBit = 1;
    const byte AutoJoinTradeBit = 2;
    static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(10);
    static readonly Task<bool> FalseTask = Task.FromResult(false);

    sealed class HubMember(string name, string rawName, Action<ChatFrame> send, DateTimeOffset now)
    {
        public string Name { get; } = name;
        public string RawName { get; } = rawName;
        public Action<ChatFrame> Send { get; } = send;
        public Dictionary<ChatChannelKind, (ushort Channel, byte Language)> Channels { get; } = [];
        public byte Language { get; set; }
        public double Tokens { get; set; } = RateBurst;
        public DateTimeOffset Refilled { get; set; } = now;
    }

    sealed class FilterRegistration(ChatHubService owner, ChatModerationFilter filter) : IDisposable
    {
        ChatModerationFilter? _filter = filter;

        public void Dispose()
        {
            var target = Interlocked.Exchange(ref _filter, null);
            if (target is not null)
                owner.RemoveModerationFilter(target);
        }
    }

    sealed record QueuedBroadcast(string Text, IReadOnlyList<ChatLineItem>? Items, Func<Player, bool>? Filter);

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly Lock _lifecycleLock = new();
    readonly Lock _filterLock = new();
    readonly Lock _hubGate = new();
    readonly Lock _clientsLock = new();

    readonly Dictionary<string, HubMember> _members = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, HubMember> _membersByRaw = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<(ChatChannelKind Kind, ushort Channel, byte LanguageKey), HashSet<HubMember>> _rooms = [];
    readonly HashSet<TcpClient> _activeClients = [];
    readonly ConcurrentDictionary<string, byte> _autoJoinedMask = new(StringComparer.OrdinalIgnoreCase);
    readonly ConditionalWeakTable<Player, object> _seenPlayers = new();
    readonly Channel<QueuedBroadcast> _broadcastQueue;
    readonly CancellationTokenSource _serviceCts = new();
    readonly Task _broadcastPump;

    volatile ChatModerationFilter[] _filters = [];
    string _ownerId = "balance-studio-chat";
    bool _registered;
    IDisposable? _clientMessageSub;
    IDisposable? _clientReadySub;
    IDisposable? _playerEnteredSub;
    IDisposable? _playerLeavingSub;

    TcpListener? _listener;
    CancellationTokenSource? _hubCts;
    IDisposable? _routeHandle;
    int _boundPort;
    long _startedAtTicks;
    long _messagesRelayed;
    bool _lastMergeLanguages;
    int _disposed;

    public ChatHubService(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
        _lastMergeLanguages = state.Current.EffectiveChatHub.MergeLanguages;
        _broadcastQueue = Channel.CreateBounded<QueuedBroadcast>(new BoundedChannelOptions(MaxBroadcastQueue)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest,
        });
        _broadcastPump = Task.Run(() => PumpBroadcastsAsync(_serviceCts.Token));
        _state.ChatHubChanged += OnConfigChanged;
    }

    public bool IsRunning
    {
        get
        {
            lock (_lifecycleLock)
                return _listener is not null && Volatile.Read(ref _disposed) == 0;
        }
    }

    public int BoundPort => Volatile.Read(ref _boundPort);

    public bool HasModerationFilters => _filters.Length > 0;

    public void Register(string ownerId)
    {
        lock (_lifecycleLock)
        {
            if (Volatile.Read(ref _disposed) != 0 || _registered) return;
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-chat" : ownerId;
            _registered = true;
            _clientMessageSub = GameEvents.ClientMessage.Add(_ownerId, OnClientMessage);
            _clientReadySub = GameEvents.ClientReady.Add(_ownerId, OnPlayerReady);
            _playerEnteredSub = GameEvents.PlayerEntered.Add(_ownerId, OnPlayerReady);
            _playerLeavingSub = GameEvents.PlayerLeaving.Add(_ownerId, OnPlayerLeaving);
        }
        SyncFromState();
    }

    public IDisposable AddModerationFilter(ChatModerationFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        lock (_filterLock)
        {
            var cur = _filters;
            var next = new ChatModerationFilter[cur.Length + 1];
            Array.Copy(cur, next, cur.Length);
            next[cur.Length] = filter;
            _filters = next;
        }
        return new FilterRegistration(this, filter);
    }

    void RemoveModerationFilter(ChatModerationFilter filter)
    {
        lock (_filterLock)
        {
            var cur = _filters;
            int idx = Array.IndexOf(cur, filter);
            if (idx < 0) return;
            if (cur.Length == 1)
            {
                _filters = [];
                return;
            }
            var next = new ChatModerationFilter[cur.Length - 1];
            if (idx > 0) Array.Copy(cur, 0, next, 0, idx);
            if (idx < cur.Length - 1) Array.Copy(cur, idx + 1, next, idx, cur.Length - idx - 1);
            _filters = next;
        }
    }

    public ChatMessageVerdict EvaluateModeration(ChatMessageContext context)
    {
        var filters = _filters;
        if (filters.Length == 0) return ChatMessageVerdict.AllowVerdict;
        ChatMessageVerdict? shadow = null;
        for (int i = 0; i < filters.Length; i++)
        {
            var verdict = filters[i](context);
            if (verdict.Action == ChatModerationAction.HardMute)
                return verdict;
            if (verdict.Action == ChatModerationAction.ShadowMute && shadow is null)
                shadow = verdict;
        }
        return shadow ?? ChatMessageVerdict.AllowVerdict;
    }

    public ChatHubConfig ApplyConfig(ChatHubConfig? config) => _state.SetChatHubConfig(config);

    public void ResetConfig() => _state.ResetChatHubConfig();

    public void SyncFromState()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.EffectiveChatHub;
        bool needRebuildRooms = false;
        lock (_lifecycleLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if (!cfg.Enabled)
            {
                StopHubLocked();
                _lastMergeLanguages = cfg.MergeLanguages;
                return;
            }

            if (_lastMergeLanguages != cfg.MergeLanguages)
            {
                _lastMergeLanguages = cfg.MergeLanguages;
                needRebuildRooms = _listener is not null;
            }

            if (_listener is null)
                StartHubLocked();
        }

        if (needRebuildRooms)
            RebuildRooms(cfg.MergeLanguages);
    }

    void OnConfigChanged() => SyncFromState();

    public ChatHubStatus GetStatus()
    {
        var cfg = _state.Current.EffectiveChatHub;
        bool running;
        int port;
        long startedAt;
        lock (_lifecycleLock)
        {
            running = _listener is not null && Volatile.Read(ref _disposed) == 0;
            port = _boundPort;
            startedAt = _startedAtTicks;
        }

        int sessions = 0;
        int globalUsers = 0;
        int tradeUsers = 0;
        lock (_hubGate)
        {
            sessions = _members.Count;
            foreach (var member in _members.Values)
            {
                if (member.Channels.ContainsKey(ChatChannelKind.Global)) globalUsers++;
                if (member.Channels.ContainsKey(ChatChannelKind.Trade)) tradeUsers++;
            }
        }

        long uptimeSeconds = running && startedAt > 0
            ? Math.Max(0, (DateTimeOffset.UtcNow.UtcTicks - startedAt) / TimeSpan.TicksPerSecond)
            : 0;

        return new ChatHubStatus(
            Enabled: cfg.Enabled,
            Running: running,
            Port: running ? port : 0,
            ConnectedSessions: sessions,
            GlobalChannelUsers: globalUsers,
            TradeChannelUsers: tradeUsers,
            MessagesRelayed: Interlocked.Read(ref _messagesRelayed),
            UptimeSeconds: uptimeSeconds);
    }

    void StartHubLocked()
    {
        TcpListener? listener = null;
        CancellationTokenSource? cts = null;
        IDisposable? route = null;
        try
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            cts = new CancellationTokenSource();
            route = ChatRoutes.Use(_ownerId, "127.0.0.1", port);

            _listener = listener;
            _hubCts = cts;
            _routeHandle = route;
            Volatile.Write(ref _boundPort, port);
            _startedAtTicks = DateTimeOffset.UtcNow.UtcTicks;
            Interlocked.Exchange(ref _messagesRelayed, 0);

            _log($"[chat-hub] listening on 127.0.0.1:{port} (ChatRoutes.Use registered)");
            _ = AcceptLoopAsync(listener, cts.Token);
        }
        catch (Exception ex)
        {
            try { route?.Dispose(); } catch { }
            try { listener?.Stop(); } catch { }
            try { cts?.Cancel(); cts?.Dispose(); } catch { }
            _listener = null;
            _hubCts = null;
            _routeHandle = null;
            Volatile.Write(ref _boundPort, 0);
            _log($"[chat-hub] failed to start: {ex.Message}");
        }
    }

    void StopHubLocked()
    {
        var route = _routeHandle;
        var listener = _listener;
        var cts = _hubCts;
        _routeHandle = null;
        _listener = null;
        _hubCts = null;
        Volatile.Write(ref _boundPort, 0);
        _startedAtTicks = 0;

        try { route?.Dispose(); } catch { }
        try { cts?.Cancel(); } catch { }
        try { listener?.Stop(); } catch { }

        TcpClient[] clients;
        lock (_clientsLock)
        {
            clients = [.. _activeClients];
            _activeClients.Clear();
        }
        foreach (var client in clients)
        {
            try { client.Dispose(); } catch { }
        }

        lock (_hubGate)
        {
            _members.Clear();
            _membersByRaw.Clear();
            _rooms.Clear();
        }
        _autoJoinedMask.Clear();

        try { cts?.Dispose(); } catch { }
    }

    async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancel)
    {
        while (!cancel.IsCancellationRequested)
        {
            TcpClient tcp;
            try
            {
                tcp = await listener.AcceptTcpClientAsync(cancel).ConfigureAwait(false);
            }
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                if (cancel.IsCancellationRequested) return;
                continue;
            }

            lock (_clientsLock)
            {
                if (cancel.IsCancellationRequested)
                {
                    try { tcp.Dispose(); } catch { }
                    return;
                }
                _activeClients.Add(tcp);
            }
            _ = ServeAsync(tcp, cancel);
        }
    }

    async Task ServeAsync(TcpClient tcp, CancellationToken hubCancel)
    {
        using var serving = CancellationTokenSource.CreateLinkedTokenSource(hubCancel);
        var outgoing = Channel.CreateBounded<ChatFrame>(new BoundedChannelOptions(MaxFrameQueue)
        {
            SingleReader = true,
        });
        Task? pump = null;
        HubMember? member = null;
        try
        {
            using (tcp)
            {
                tcp.NoDelay = true;
                tcp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                var stream = tcp.GetStream();
                var hello = await ReadHelloAsync(stream, serving.Token).ConfigureAwait(false);
                if (hello is null) return;

                member = EnterMember(hello.Name, frame =>
                {
                    if (!outgoing.Writer.TryWrite(frame))
                        serving.Cancel();
                });

                var cfg = _state.Current.EffectiveChatHub;
                ApplyHelloAutoJoin(member, cfg);

                pump = PumpFramesAsync(stream, outgoing.Reader, serving.Token);
                outgoing.Writer.TryWrite(new ChatFrame(ChatFrame.Welcome, member.Name));

                while (await ChatWire.ReadAsync(stream, serving.Token).ConfigureAwait(false) is { } frame)
                    HandleFrame(member, frame);
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or OperationCanceledException or ObjectDisposedException or SocketException)
        {
        }
        finally
        {
            if (member is not null)
                LeaveMember(member);
            outgoing.Writer.TryComplete();
            await serving.CancelAsync().ConfigureAwait(false);
            if (pump is not null)
                await pump.ConfigureAwait(false);
            lock (_clientsLock)
                _activeClients.Remove(tcp);
        }
    }

    static async Task<ChatFrame?> ReadHelloAsync(Stream stream, CancellationToken cancel)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(HelloTimeout);
        var frame = await ChatWire.ReadAsync(stream, deadline.Token).ConfigureAwait(false);
        return frame is { Type: ChatFrame.Hello } ? frame : null;
    }

    static async Task PumpFramesAsync(Stream stream, ChannelReader<ChatFrame> frames, CancellationToken cancel)
    {
        try
        {
            await foreach (var frame in frames.ReadAllAsync(cancel).ConfigureAwait(false))
                await ChatWire.WriteAsync(stream, frame, cancel).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or OperationCanceledException or ObjectDisposedException or SocketException)
        {
        }
    }

    internal static string SanitizeMemberName(string? name)
    {
        if (ChatWire.ValidName(name)) return name!;
        if (string.IsNullOrWhiteSpace(name)) return "Player";
        var sb = new StringBuilder(Math.Min(name.Length, ChatWire.MaxName));
        foreach (char c in name)
        {
            if (sb.Length >= ChatWire.MaxName) break;
            sb.Append(char.IsLetterOrDigit(c) || c is '_' or '-' ? c : '_');
        }
        string cleaned = sb.ToString().Trim('_');
        if (cleaned.Length == 0) cleaned = "Player";
        if (cleaned.Length > ChatWire.MaxName) cleaned = cleaned[..ChatWire.MaxName];
        return ChatWire.ValidName(cleaned) ? cleaned : "Player";
    }

    HubMember EnterMember(string? rawName, Action<ChatFrame> send)
    {
        string baseName = SanitizeMemberName(rawName);
        string rawKey = string.IsNullOrWhiteSpace(rawName) ? baseName : rawName.Trim();
        lock (_hubGate)
        {
            string free = baseName;
            for (int n = 1; _members.ContainsKey(free); n++)
            {
                string suffix = $"_{n}";
                int prefixLen = Math.Max(1, ChatWire.MaxName - suffix.Length);
                string prefix = baseName.Length > prefixLen ? baseName[..prefixLen] : baseName;
                free = prefix + suffix;
            }
            var member = new HubMember(free, rawKey, send, DateTimeOffset.UtcNow);
            _members[free] = member;
            if (!string.Equals(rawKey, free, StringComparison.OrdinalIgnoreCase))
                _membersByRaw[rawKey] = member;
            return member;
        }
    }

    void LeaveMember(HubMember member)
    {
        lock (_hubGate)
        {
            foreach (var (kind, room) in member.Channels)
                RemoveFromRoomLocked(member, kind, room, _lastMergeLanguages);
            member.Channels.Clear();

            if (_members.TryGetValue(member.Name, out var cur) && ReferenceEquals(cur, member))
                _members.Remove(member.Name);
            if (_membersByRaw.TryGetValue(member.RawName, out var curRaw) && ReferenceEquals(curRaw, member))
                _membersByRaw.Remove(member.RawName);
        }
    }

    void ApplyHelloAutoJoin(HubMember member, ChatHubConfig cfg)
    {
        lock (_hubGate)
        {
            if (cfg.AutoJoinGlobal && !member.Channels.ContainsKey(ChatChannelKind.Global))
                JoinLocked(member, ChatChannelKind.Global, (ushort)cfg.DefaultGlobalChannel, 0, cfg.MergeLanguages);
            if (cfg.AutoJoinTrade && !member.Channels.ContainsKey(ChatChannelKind.Trade))
                JoinLocked(member, ChatChannelKind.Trade, (ushort)cfg.DefaultTradeChannel, 0, cfg.MergeLanguages);
        }
    }

    void RebuildRooms(bool mergeLanguages)
    {
        lock (_hubGate)
        {
            _rooms.Clear();
            foreach (var member in _members.Values)
            {
                foreach (var (kind, room) in member.Channels)
                {
                    var key = (kind, room.Channel, mergeLanguages ? (byte)0 : room.Language);
                    if (!_rooms.TryGetValue(key, out var set))
                        _rooms[key] = set = [];
                    set.Add(member);
                }
            }
        }
    }

    void JoinLocked(HubMember member, ChatChannelKind kind, ushort channel, byte language, bool mergeLanguages)
    {
        if (channel == 0) channel = 1;
        if (member.Channels.TryGetValue(kind, out var current))
            RemoveFromRoomLocked(member, kind, current, mergeLanguages);
        member.Language = language;
        var room = (channel, language);
        member.Channels[kind] = room;
        var key = (kind, channel, mergeLanguages ? (byte)0 : language);
        if (!_rooms.TryGetValue(key, out var set))
            _rooms[key] = set = [];
        set.Add(member);
    }

    void RemoveFromRoomLocked(HubMember member, ChatChannelKind kind, (ushort Channel, byte Language) room, bool mergeLanguages)
    {
        byte langKey = mergeLanguages ? (byte)0 : room.Language;
        var key = (kind, room.Channel, langKey);
        if (_rooms.TryGetValue(key, out var set) && set.Remove(member) && set.Count == 0)
            _rooms.Remove(key);
        else if (langKey != 0)
        {
            var mergedKey = (kind, room.Channel, (byte)0);
            if (_rooms.TryGetValue(mergedKey, out var mSet) && mSet.Remove(member) && mSet.Count == 0)
                _rooms.Remove(mergedKey);
        }
    }

    void HandleFrame(HubMember member, ChatFrame frame)
    {
        var cfg = _state.Current.EffectiveChatHub;
        switch (frame.Type)
        {
            case ChatFrame.Join:
                HandleJoin(member, frame, cfg);
                break;
            case ChatFrame.Say:
                HandleSay(member, frame, cfg);
                break;
            case ChatFrame.Whisper:
                HandleWhisper(member, frame, cfg);
                break;
        }
    }

    void HandleJoin(HubMember member, ChatFrame frame, ChatHubConfig cfg)
    {
        if (frame is not { Kind: ChatChannelKind.Global or ChatChannelKind.Trade, Channel: { } channel })
            return;
        var kind = frame.Kind.Value;
        ushort target = channel == InstanceChat.AnyChannel || channel == 0
            ? (ushort)(kind == ChatChannelKind.Global ? cfg.DefaultGlobalChannel : cfg.DefaultTradeChannel)
            : channel;
        lock (_hubGate)
            JoinLocked(member, kind, target, frame.Language ?? 0, cfg.MergeLanguages);
    }

    void HandleSay(HubMember member, ChatFrame frame, ChatHubConfig cfg)
    {
        if (frame.Kind is not (ChatChannelKind.Global or ChatChannelKind.Trade))
            return;
        var kind = frame.Kind.Value;
        var clean = ChatWire.CleanLine(frame);
        if (clean.Text is not { Length: > 0 } text)
            return;

        (ushort Channel, byte Language) room;
        lock (_hubGate)
        {
            if (!member.Channels.TryGetValue(kind, out room))
            {
                if (!cfg.AutoJoinOnSay) return;
                ushort defaultChannel = (ushort)(kind == ChatChannelKind.Global ? cfg.DefaultGlobalChannel : cfg.DefaultTradeChannel);
                byte lang = frame.Language ?? member.Language;
                JoinLocked(member, kind, defaultChannel, lang, cfg.MergeLanguages);
                room = (defaultChannel, lang);
            }
            if (!SpendLocked(member))
                return;
        }

        var typedChannel = kind == ChatChannelKind.Global ? TypedChannel.Global : TypedChannel.Trade;
        var verdict = EvaluateModeration(new ChatMessageContext(
            SenderName: member.Name,
            AccountName: TryFindAccountName(member.RawName, member.Name),
            Channel: typedChannel,
            ChannelNumber: room.Channel,
            Text: text,
            HasItems: clean.Items is { Count: > 0 },
            Player: TryFindPlayer(member.RawName, member.Name)));

        if (verdict.Action == ChatModerationAction.HardMute)
            return;

        var outgoing = ChatWire.Fitted(new ChatFrame(ChatFrame.Line, member.Name, kind, Text: text, Items: clean.Items));
        if (verdict.Action == ChatModerationAction.ShadowMute)
        {
            member.Send(outgoing);
            return;
        }

        HubMember[] listeners;
        lock (_hubGate)
        {
            var key = (kind, room.Channel, cfg.MergeLanguages ? (byte)0 : room.Language);
            if (!_rooms.TryGetValue(key, out var set) || set.Count == 0)
                return;
            listeners = [.. set];
        }
        foreach (var listener in listeners)
            listener.Send(outgoing);
        Interlocked.Increment(ref _messagesRelayed);
    }

    void HandleWhisper(HubMember member, ChatFrame frame, ChatHubConfig cfg)
    {
        if (string.IsNullOrWhiteSpace(frame.Name))
            return;
        string requestedTarget = frame.Name.Trim();
        var clean = ChatWire.CleanLine(frame);
        if (clean.Text is not { Length: > 0 } text)
            return;

        HubMember? target;
        lock (_hubGate)
        {
            if (!SpendLocked(member))
                return;
            _members.TryGetValue(requestedTarget, out target);
            if (target is null)
                _membersByRaw.TryGetValue(requestedTarget, out target);
            if (target is null)
            {
                string sanitized = SanitizeMemberName(requestedTarget);
                _members.TryGetValue(sanitized, out target);
            }
        }

        var verdict = EvaluateModeration(new ChatMessageContext(
            SenderName: member.Name,
            AccountName: TryFindAccountName(member.RawName, member.Name),
            Channel: TypedChannel.Whisper,
            ChannelNumber: null,
            Text: text,
            HasItems: clean.Items is { Count: > 0 },
            Player: TryFindPlayer(member.RawName, member.Name),
            WhisperTarget: target?.Name ?? requestedTarget));

        if (verdict.Action == ChatModerationAction.HardMute)
            return;

        if (verdict.Action == ChatModerationAction.ShadowMute)
        {
            string echoName = ChatWire.ValidMember(target?.Name) ? target!.Name : SanitizeMemberName(requestedTarget);
            member.Send(ChatWire.Fitted(new ChatFrame(ChatFrame.Whispered, echoName, Text: text, Items: clean.Items)));
            return;
        }

        if (target is null)
        {
            string offlineName = ChatWire.ValidMember(requestedTarget) ? requestedTarget : SanitizeMemberName(requestedTarget);
            member.Send(new ChatFrame(ChatFrame.Offline, offlineName));
            return;
        }

        if (!cfg.AllowWhisperAcrossLanguages && target.Language != member.Language)
        {
            member.Send(new ChatFrame(ChatFrame.Offline, target.Name));
            return;
        }

        target.Send(ChatWire.Fitted(new ChatFrame(ChatFrame.Whisper, member.Name, Text: text, Items: clean.Items)));
        member.Send(ChatWire.Fitted(new ChatFrame(ChatFrame.Whispered, target.Name, Text: text, Items: clean.Items)));
        Interlocked.Increment(ref _messagesRelayed);
    }

    static bool SpendLocked(HubMember member)
    {
        var now = DateTimeOffset.UtcNow;
        member.Tokens = Math.Min(RateBurst, member.Tokens + (now - member.Refilled).TotalSeconds);
        member.Refilled = now;
        if (member.Tokens >= 1)
        {
            member.Tokens -= 1;
            return true;
        }
        member.Send(new ChatFrame(ChatFrame.TooFast));
        return false;
    }

    static Player? TryFindPlayer(string rawName, string memberName)
    {
        foreach (var p in Program.InGame.Keys)
        {
            if (p.Closed || !p.HasClient) continue;
            string name = Program.CharacterName(p);
            if (string.Equals(name, rawName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, memberName, StringComparison.OrdinalIgnoreCase))
                return p;
        }
        return null;
    }

    static string? TryFindAccountName(string rawName, string memberName) =>
        TryFindPlayer(rawName, memberName)?.Character.Account;

    // Non-async fast path ensures zero allocations when no moderation filters are active.
    internal Task<bool> OnClientMessage(ClientMessage msg)
    {
        if (Volatile.Read(ref _disposed) != 0)
            return FalseTask;
        var filters = _filters;
        if (filters.Length == 0)
            return FalseTask;
        return OnClientMessageSlowAsync(msg);
    }

    async Task<bool> OnClientMessageSlowAsync(ClientMessage msg)
    {
        if (string.IsNullOrWhiteSpace(msg.Text))
            return false;
        if (msg.Text.TrimStart().StartsWith('/'))
            return false;

        var (channel, rawBody) = InstanceChat.SplitChannel(msg.Text);
        // Let the TCP hub handle Global/Trade moderation when running so item links remain intact on ShadowMute.
        if (channel is TypedChannel.Global or TypedChannel.Trade && IsRunning)
            return false;

        string cleanText = ChatWire.Clean(rawBody);
        if (string.IsNullOrWhiteSpace(cleanText))
            return false;

        string senderName = Program.CharacterName(msg.Player);
        string? whisperTarget = null;
        string bodyText = cleanText;
        if (channel == TypedChannel.Whisper)
        {
            int space = cleanText.IndexOf(' ');
            if (space <= 0) return false;
            whisperTarget = cleanText[..space];
            bodyText = cleanText[(space + 1)..].TrimStart();
            if (bodyText.Length == 0) return false;
        }

        var verdict = EvaluateModeration(new ChatMessageContext(
            SenderName: senderName,
            AccountName: msg.Player.Character.Account,
            Channel: channel,
            ChannelNumber: null,
            Text: bodyText,
            HasItems: msg.Links.Count > 0,
            Player: msg.Player,
            WhisperTarget: whisperTarget));

        if (verdict.Action == ChatModerationAction.Allow)
            return false;

        var outbox = msg.Player.Connection.Outbox;
        if (verdict.Action == ChatModerationAction.HardMute)
        {
            if (outbox is not null && !string.IsNullOrWhiteSpace(verdict.Reason))
            {
                try { await outbox(InstanceChat.ChatLine(verdict.Reason), "0x0017 chat muted").ConfigureAwait(false); }
                catch (Exception e) when (e is IOException or ObjectDisposedException) { }
            }
            return true;
        }

        if (outbox is not null)
        {
            byte[] echo = channel == TypedChannel.Whisper && whisperTarget is not null
                ? InstanceChat.ChatLine(bodyText, "@" + whisperTarget, InstanceChat.WhisperSentFlag)
                : InstanceChat.ChatLine(bodyText, InstanceChat.Sender(channel, senderName));
            try { await outbox(echo, "0x0017 chat shadow echo").ConfigureAwait(false); }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }
        return true;
    }

    Task OnPlayerReady(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0)
            return Task.CompletedTask;
        var cfg = _state.Current.EffectiveChatHub;
        if (!cfg.Enabled || !player.HasClient || player.Closed)
            return Task.CompletedTask;
        if (!cfg.AutoJoinGlobal && !cfg.AutoJoinTrade)
            return Task.CompletedTask;
        if (!_seenPlayers.TryAdd(player, new object()))
            return Task.CompletedTask;
        return AutoJoinPlayerAsync(player, cfg);
    }

    async Task AutoJoinPlayerAsync(Player player, ChatHubConfig cfg)
    {
        string charName = Program.CharacterName(player);
        if (string.IsNullOrWhiteSpace(charName))
            return;

        byte mask = _autoJoinedMask.GetOrAdd(charName, 0);
        byte added = 0;

        if (cfg.AutoJoinGlobal && (mask & AutoJoinGlobalBit) == 0)
        {
            added |= AutoJoinGlobalBit;
            EnsureMemberJoined(charName, ChatChannelKind.Global, (ushort)cfg.DefaultGlobalChannel, cfg.MergeLanguages);
        }
        if (cfg.AutoJoinTrade && (mask & AutoJoinTradeBit) == 0)
        {
            added |= AutoJoinTradeBit;
            EnsureMemberJoined(charName, ChatChannelKind.Trade, (ushort)cfg.DefaultTradeChannel, cfg.MergeLanguages);
        }

        if (added == 0)
            return;

        _autoJoinedMask.AddOrUpdate(charName, added, (_, prev) => (byte)(prev | added));

        if (!cfg.BroadcastJoinNotice || player.Connection.Outbox is not { } outbox || player.Closed || player.LeavingArea)
            return;

        if ((added & AutoJoinGlobalBit) != 0)
        {
            try
            {
                await outbox(
                    InstanceChat.ChannelJoined(ChatChannelKind.Global, (ushort)cfg.DefaultGlobalChannel, 0),
                    $"0x0135 auto-joined Global #{cfg.DefaultGlobalChannel}").ConfigureAwait(false);
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }
        if ((added & AutoJoinTradeBit) != 0)
        {
            try
            {
                await outbox(
                    InstanceChat.ChannelJoined(ChatChannelKind.Trade, (ushort)cfg.DefaultTradeChannel, 0),
                    $"0x0135 auto-joined Trade #{cfg.DefaultTradeChannel}").ConfigureAwait(false);
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }
    }

    void EnsureMemberJoined(string charName, ChatChannelKind kind, ushort channel, bool mergeLanguages)
    {
        lock (_hubGate)
        {
            if (!_members.TryGetValue(charName, out var member) && !_membersByRaw.TryGetValue(charName, out member))
            {
                string sanitized = SanitizeMemberName(charName);
                if (!_members.TryGetValue(sanitized, out member))
                    return;
            }
            if (!member.Channels.ContainsKey(kind))
                JoinLocked(member, kind, channel, 0, mergeLanguages);
        }
    }

    Task OnPlayerLeaving(Player player, string why)
    {
        if (why == "disconnected" && !player.LeavingArea && player.PendingTransfer is null)
            _autoJoinedMask.TryRemove(Program.CharacterName(player), out _);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Queues a system chat broadcast to run asynchronously on a background pump without blocking hot game frames.
    /// </summary>
    public bool QueueSystemLine(string text, IReadOnlyList<ChatLineItem>? items = null, Func<Player, bool>? recipientFilter = null)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        string clean = ChatWire.Clean(text).Trim();
        if (clean.Length == 0) return false;
        return _broadcastQueue.Writer.TryWrite(new QueuedBroadcast(clean, items, recipientFilter));
    }

    async Task PumpBroadcastsAsync(CancellationToken cancel)
    {
        try
        {
            await foreach (var entry in _broadcastQueue.Reader.ReadAllAsync(cancel).ConfigureAwait(false))
            {
                try { await BroadcastSystemLineAsync(entry.Text, entry.Items, entry.Filter).ConfigureAwait(false); }
                catch (Exception ex) { _log($"[chat-hub] queued broadcast error: {ex.Message}"); }
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>
    /// Broadcasts a system chat line (S→C 0x0017 with SystemBypassFlag and optional native item links)
    /// to online players asynchronously. Builds a fresh byte[] per recipient because Outbox encrypts in place.
    /// </summary>
    public Task<int> BroadcastSystemLineAsync(
        string text,
        IReadOnlyList<ChatLineItem>? items = null,
        Func<Player, bool>? recipientFilter = null)
    {
        string clean = ChatWire.Clean(text).Trim();
        if (clean.Length == 0)
            return Task.FromResult(0);

        var targets = new List<(Player Player, Func<byte[], string?, Task> Outbox)>();
        foreach (var player in Program.InGame.Keys)
        {
            if (player is not { HasClient: true, Closed: false, LeavingArea: false, Connection.Outbox: { } outbox })
                continue;
            if (recipientFilter is not null && !recipientFilter(player))
                continue;
            targets.Add((player, outbox));
        }
        if (targets.Count == 0)
            return Task.FromResult(0);

        return Task.Run(() => DeliverSystemLineAsync(
            clean,
            items,
            targets,
            static async (target, bytes, log) =>
            {
                try { await target.Outbox(bytes, log).ConfigureAwait(false); }
                catch (Exception e) when (e is IOException or ObjectDisposedException) { }
            }));
    }

    internal static async Task<int> DeliverSystemLineAsync<TRecipient>(
        string text,
        IReadOnlyList<ChatLineItem>? items,
        IReadOnlyList<TRecipient> recipients,
        Func<TRecipient, byte[], string, Task> sendAsync)
    {
        string clean = ChatWire.Clean(text).Trim();
        if (clean.Length == 0 || recipients.Count == 0)
            return 0;

        int sent = 0;
        for (int i = 0; i < recipients.Count; i++)
        {
            // Outbox encrypts buffers in place (Salsa20); every recipient must receive a brand-new byte[].
            byte[] packet = InstanceChat.ChatLine(clean, sender: "", flags: InstanceChat.SystemBypassFlag, items: items);
            await sendAsync(recipients[i], packet, "0x0017 system broadcast").ConfigureAwait(false);
            sent++;
        }
        return sent;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _state.ChatHubChanged -= OnConfigChanged;
        _broadcastQueue.Writer.TryComplete();
        try { _serviceCts.Cancel(); } catch { }

        lock (_lifecycleLock)
        {
            _clientMessageSub?.Dispose();
            _clientMessageSub = null;
            _clientReadySub?.Dispose();
            _clientReadySub = null;
            _playerEnteredSub?.Dispose();
            _playerEnteredSub = null;
            _playerLeavingSub?.Dispose();
            _playerLeavingSub = null;
            StopHubLocked();
        }

        lock (_filterLock)
            _filters = [];

        try { _serviceCts.Dispose(); } catch { }
    }
}
