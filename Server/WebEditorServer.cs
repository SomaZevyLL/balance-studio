using System.IO.Compression;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer : IDisposable
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    readonly int _port;
    readonly string _webRoot;
    readonly LocalSpritePack _sprites;
    readonly BalanceStudioState _state;
    readonly AccessControl _access;
    readonly StashAdminService _stashAdmin;
    readonly SkipCampaignService _skipCampaign;
    readonly ConvenienceService _convenience;
    readonly ChatHubService? _chatHub;
    readonly DropFeedService? _dropFeed;
    readonly DeathRecapService? _deathRecap;
    readonly ModerationService? _moderation;
    CurrencyExchangeCatalogBridge? _currencyExchangeCatalog;
    readonly CurrencyExchangeEngine? _currencyExchange;
    LabEnchantCatalogBridge? _labEnchantCatalog;
    readonly LabEnchantOrbEngine? _labEnchantOrb;
    CadiroFatedCatalogBridge? _cadiroFatedCatalog;
    readonly CadiroFatedEngine? _cadiroFated;
    readonly MirageRestoredEngine? _mirageRestored;
    readonly V14Engine? _v14Engine;
    readonly GemCatalogBridge _catalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly UniqueBalanceHooks _uniqueHooks;
    readonly IdolCatalogBridge _idolCatalog;
    readonly IdolBalanceHooks _idolHooks;
    readonly IdolSystemService _idolSystem;
    readonly LootCatalogBridge _lootCatalog;
    readonly LootBalanceHooks _lootHooks;
    readonly GambaCatalogBridge _gambaCatalog;
    readonly CosmeticsDropsEngine _cosmeticsDrops;
    readonly PetAutoLootEngine _petAutoLoot;
    readonly ModCatalogBridge _modBridge;
    readonly CraftingPoolsEngine _craftingEngine;
    readonly VaalCorruptionEngine _vaalEngine;
    readonly SynthesisEngine _synthEngine;
    readonly LeagueMechanicsEngine _leaguesEngine;
    readonly MonsterDifficultyEngine _monsterDifficultyEngine;
    readonly CampaignProgressionEngine _campaignEngine;
    readonly PlayerTelemetryService _telemetryService;
    readonly ChallengesEngine _challengesEngine;
    readonly LadderService _ladderService;
    readonly ConsoleCommandService _console;
    readonly PresetManager _presets;
    readonly RevisionHistoryService _revisions;
    readonly Action<string> _log;
    readonly object _listenerLock = new();
    static readonly AsyncLocal<Action<int>?> BeforeSendResponse = new();

    sealed class ListenerGroup
    {
        public HttpListener? Http;
        public readonly List<TcpListener> Tcp = [];
        public readonly SemaphoreSlim Slots = new(16, 16);
        public readonly CancellationTokenSource Shutdown = new();
        public readonly HashSet<Task> Active = [];
        public bool IsListening => Http?.IsListening == true || Tcp.Count > 0;
        public bool IsTcpFallback => Tcp.Count > 0;

        // Called under _listenerLock after detaching this generation. Close the ports
        // synchronously for rebind, but never wait on a request that initiated it.
        public async Task StopAndCloseAsync()
        {
            Shutdown.Cancel();
            if (Http is { } http)
            {
                try { http.Stop(); } catch { }
                try { http.Close(); } catch { }
            }
            foreach (var tcp in Tcp)
            {
                try { tcp.Stop(); } catch { }
            }
            try { await Task.WhenAll(Active).ConfigureAwait(false); }
            finally
            {
                Shutdown.Dispose();
                Slots.Dispose();
            }
        }
    }

    ListenerGroup? _mainGroup;
    ListenerGroup? _portalGroup;
    Task _draining = Task.CompletedTask;
    CancellationTokenRegistration _stoppingRegistration;
    bool _listeningExternal;
    bool _usingTcpFallback;
    string _boundPrefix = "";
    string? _listenerFallbackError;
    bool _portalRunning;
    bool _portalListeningExternal;
    bool _portalUsingTcpFallback;
    string _portalBoundPrefix = "";
    string? _portalFallbackError;
    int _portalBoundPort;
    internal bool ForceTcpFallback { get; set; }
    int _disposed;
    readonly SemaphoreSlim _mutationGate = new(1, 1);
    static readonly AsyncLocal<CancellationToken> RequestToken = new();
    bool IsStopping() => Volatile.Read(ref _disposed) != 0 || RequestToken.Value.IsCancellationRequested;
    sealed class BodyTooLargeException : IOException;
    const int MaxBodyBytes = 8 * 1024 * 1024;

    public WebEditorServer(
        int port,
        string modFolder,
        BalanceStudioState state,
        AccessControl access,
        StashAdminService stashAdmin,
        SkipCampaignService skipCampaign,
        ConvenienceService convenience,
        ChatHubService? chatHub,
        DropFeedService? dropFeed,
        DeathRecapService? deathRecap,
        GemCatalogBridge catalog,
        UniqueCatalogBridge uniqueCatalog,
        UniqueBalanceHooks uniqueHooks,
        IdolCatalogBridge idolCatalog,
        IdolBalanceHooks idolHooks,
        IdolSystemService idolSystem,
        LootCatalogBridge lootCatalog,
        LootBalanceHooks lootHooks,
        GambaCatalogBridge gambaCatalog,
        CosmeticsDropsEngine cosmeticsDrops,
        PetAutoLootEngine petAutoLoot,
        ModCatalogBridge modBridge,
        CraftingPoolsEngine craftingEngine,
        VaalCorruptionEngine vaalEngine,
        SynthesisEngine synthEngine,
        LeagueMechanicsEngine leaguesEngine,
        MonsterDifficultyEngine monsterDifficultyEngine,
        CampaignProgressionEngine campaignEngine,
        PlayerTelemetryService telemetryService,
        ChallengesEngine challengesEngine,
        LadderService ladderService,
        ConsoleCommandService console,
        PresetManager presets,
        Action<string> log,
        ModerationService? moderation = null,
        CurrencyExchangeCatalogBridge? currencyExchangeCatalog = null,
        CurrencyExchangeEngine? currencyExchange = null,
        LabEnchantCatalogBridge? labEnchantCatalog = null,
        LabEnchantOrbEngine? labEnchantOrb = null,
        CadiroFatedCatalogBridge? cadiroFatedCatalog = null,
        CadiroFatedEngine? cadiroFated = null,
        V14Engine? v14Engine = null,
        MirageRestoredEngine? mirageRestored = null)
    {
        _port = port;
        _sprites = new LocalSpritePack(modFolder);
        _webRoot = Path.GetFullPath(Path.Combine(modFolder, "Web"));
        _state = state;
        _saveStates = new SaveStateService(state);
        _access = access;
        _stashAdmin = stashAdmin;
        _skipCampaign = skipCampaign;
        _convenience = convenience;
        _chatHub = chatHub;
        _dropFeed = dropFeed;
        _deathRecap = deathRecap;
        _moderation = moderation;
        _currencyExchangeCatalog = currencyExchangeCatalog;
        _currencyExchange = currencyExchange;
        _labEnchantCatalog = labEnchantCatalog;
        _labEnchantOrb = labEnchantOrb;
        _cadiroFatedCatalog = cadiroFatedCatalog;
        _cadiroFated = cadiroFated;
        _mirageRestored = mirageRestored;
        _v14Engine = v14Engine;
        _catalog = catalog;
        _uniqueCatalog = uniqueCatalog;
        _coreStatus = new("Agents", uniqueCatalog.All.Select(u => u.Name));
        _uniqueHooks = uniqueHooks;
        _idolCatalog = idolCatalog;
        _idolHooks = idolHooks;
        _idolSystem = idolSystem;
        _lootCatalog = lootCatalog;
        _lootHooks = lootHooks;
        _gambaCatalog = gambaCatalog;
        _cosmeticsDrops = cosmeticsDrops;
        _petAutoLoot = petAutoLoot;
        _modBridge = modBridge;
        _craftingEngine = craftingEngine;
        _vaalEngine = vaalEngine;
        _synthEngine = synthEngine;
        _leaguesEngine = leaguesEngine;
        _monsterDifficultyEngine = monsterDifficultyEngine;
        _campaignEngine = campaignEngine;
        _telemetryService = telemetryService;
        _challengesEngine = challengesEngine;
        _ladderService = ladderService;
        _console = console;
        _presets = presets;
        _revisions = new RevisionHistoryService(state, access, log);
        _log = log;
    }

    internal RevisionHistoryService Revisions => _revisions;
    bool IsAdminListening => _mainGroup?.IsListening == true;
    public bool IsListening => IsAdminListening;
    public bool UsingTcpFallback => _usingTcpFallback;
    public bool PortalRunning => _portalRunning;
    public bool PortalUsingTcpFallback => _portalUsingTcpFallback;
    public string BoundPrefix => _boundPrefix;
    public string PortalBoundPrefix => _portalBoundPrefix;

    public static string FormatWebStatus(bool enabled, int port, bool isListening, bool usingTcpFallback)
    {
        if (!enabled) return "off";
        if (!isListening) return "FAILED";
        return usingTcpFallback
            ? $"http://localhost:{port}/ (tcp-fallback)"
            : $"http://localhost:{port}/";
    }

    public string NetshUrlAclCommand => $"netsh http add urlacl url=http://+:{_port}/ user=Everyone";
    public string PortalNetshUrlAclCommand(int portalPort) => $"netsh http add urlacl url=http://+:{portalPort}/ user=Everyone";

    public void Start(CancellationToken stopping)
    {
        var registration = stopping.Register(Dispose);
        lock (_listenerLock)
        {
            if (_disposed != 0)
            {
                registration.Unregister();
                return;
            }
            _stoppingRegistration.Unregister();
            _stoppingRegistration = registration;
        }
        var cfg = _access.Current;
        ApplyListenerMode(cfg.ListenExternal, cfg.PortalPortEnabled, cfg.PortalPort);
    }

    void Retire(ref ListenerGroup? current)
    {
        var old = Interlocked.Exchange(ref current, null);
        if (old is null) return;
        var drained = old.StopAndCloseAsync();
        _draining = _draining.IsCompletedSuccessfully ? drained : Task.WhenAll(_draining, drained);
    }

    public (bool ListeningExternal, string BoundPrefix, string? FallbackError) ApplyListenerMode(bool wantExternal, bool? portalEnabled = null, int? portalPort = null, bool keepAdmin = false)
    {
        var cfg = _access.Current;
        bool wantPortal = portalEnabled ?? cfg.PortalPortEnabled;
        int targetPortalPort = portalPort ?? cfg.PortalPort;

        lock (_listenerLock)
        {
            if (Volatile.Read(ref _disposed) != 0)
                return (false, "", "Server disposed");

            // Port changes on the guest portal must not interrupt admin requests.
            bool restartAdmin = !keepAdmin || _mainGroup?.IsListening != true;
            if (restartAdmin) Retire(ref _mainGroup);
            Retire(ref _portalGroup);

            if (restartAdmin)
            {
                _listenerFallbackError = null;
                _usingTcpFallback = false;
            }
            _portalRunning = false;
            _portalListeningExternal = false;
            _portalUsingTcpFallback = false;
            _portalBoundPrefix = "";
            _portalFallbackError = null;
            _portalBoundPort = targetPortalPort;

            // 1. Primary Admin + Editor Listener (_port)
            if (restartAdmin)
            {
                StartOneListener(
                    _port,
                    wantExternal,
                    isPortal: false,
                    ForceTcpFallback,
                    out var mainGroup,
                    out _listeningExternal,
                    out _usingTcpFallback,
                    out _boundPrefix,
                    out _listenerFallbackError);
                _mainGroup = mainGroup;
                StartAcceptLoops(mainGroup, isPortalOnly: false);
            }

            // 2. Secondary Isolated Read-Only Portal Listener (targetPortalPort)
            if (wantPortal)
            {
                if (targetPortalPort == _port)
                {
                    _portalFallbackError = $"Portal port ({targetPortalPort}) cannot be the same as admin port ({_port}).";
                    _log($"guest portal listener skipped: {_portalFallbackError}");
                }
                else
                {
                    StartOneListener(
                        targetPortalPort,
                        wantExternal,
                        isPortal: true,
                        ForceTcpFallback,
                        out var pGroup,
                        out _portalListeningExternal,
                        out _portalUsingTcpFallback,
                        out _portalBoundPrefix,
                        out _portalFallbackError);
                    _portalGroup = pGroup;
                    _portalRunning = pGroup?.IsListening == true;
                    StartAcceptLoops(pGroup, isPortalOnly: true);
                }
            }

            return (_listeningExternal, _boundPrefix, _listenerFallbackError);
        }
    }

    // Register both accepts and requests under the same lock as Retire. A queued
    // worker owns its group's token and slots until the worker has actually exited.
    void RunTracked(ListenerGroup group, Func<CancellationToken, Task> work)
    {
        var stopping = group.Shutdown.Token;
        var task = Task.Run(async () =>
        {
            try { await work(stopping).ConfigureAwait(false); }
            catch (Exception ex) { _log($"HTTP handler failed: {ex.GetType().Name}"); }
        });
        group.Active.Add(task);
        _ = task.ContinueWith(t =>
        {
            lock (_listenerLock) group.Active.Remove(t);
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    void StartAcceptLoops(ListenerGroup? group, bool isPortalOnly)
    {
        if (group is null) return;
        if (group.Http is { } http)
        {
            RunTracked(group, ct => AcceptLoopAsync(group, http, isPortalOnly, ct));
            return;
        }
        foreach (var tcp in group.Tcp)
            RunTracked(group, ct => AcceptTcpLoopAsync(group, tcp, isPortalOnly, ct));
    }

    static bool IsHttpSysUnavailable(Exception ex) =>
        ex is PlatformNotSupportedException
        || ex is HttpListenerException { ErrorCode: 6 } // ERROR_INVALID_HANDLE (HTTP.sys disabled / sandboxed)
        || ex is HttpListenerException { ErrorCode: 50 }; // ERROR_NOT_SUPPORTED

    void StartOneListener(
        int port,
        bool wantExternal,
        bool isPortal,
        bool forceTcpFallback,
        out ListenerGroup? started,
        out bool listeningExternal,
        out bool usingTcpFallback,
        out string boundPrefix,
        out string? fallbackError)
    {
        string label = isPortal ? "guest portal" : "web editor";
        fallbackError = null;
        usingTcpFallback = false;

        if (forceTcpFallback)
        {
            TryStartTcpLocalListener(port, label, isPortal, "forced tcp-fallback",
                out started, out listeningExternal, out usingTcpFallback, out boundPrefix, out fallbackError);
            return;
        }

        string? lastHttpError = null;
        bool skipLocalHttp = false;

        if (wantExternal)
        {
            string extPrefix = $"http://+:{port}/";
            var extListener = new HttpListener();
            extListener.Prefixes.Add(extPrefix);
            try
            {
                extListener.Start();
                started = new ListenerGroup { Http = extListener };
                listeningExternal = true;
                boundPrefix = extPrefix;
                _log($"{label} listener started on {extPrefix} (LAN / VPN enabled)");
                return;
            }
            catch (Exception ex)
            {
                fallbackError = ex.Message;
                lastHttpError = ex.Message;
                skipLocalHttp = IsHttpSysUnavailable(ex);
                _log($"external {label} listener ({extPrefix}) failed ({ex.Message}); falling back to localhost. Hint: netsh http add urlacl url=http://+:{port}/ user=Everyone");
                try { extListener.Close(); } catch { }
            }
        }

        string localPrefix = $"http://localhost:{port}/";
        string ipPrefix = $"http://127.0.0.1:{port}/";
        bool retryLocalOnly = false;

        if (!skipLocalHttp)
        {
            var localListener = new HttpListener();
            localListener.Prefixes.Add(localPrefix);
            bool addedIp = false;
            try
            {
                localListener.Prefixes.Add(ipPrefix);
                addedIp = true;
            }
            catch (Exception ex)
            {
                _log($"{label} listener could not add {ipPrefix}: {ex.Message}");
            }

            try
            {
                localListener.Start();
                started = new ListenerGroup { Http = localListener };
                listeningExternal = false;
                boundPrefix = addedIp ? $"{localPrefix}, {ipPrefix}" : localPrefix;
                if (isPortal)
                    _log($"{label} listener started on {boundPrefix} (strict read-only)");
                return;
            }
            catch (Exception ex) when (addedIp && !IsHttpSysUnavailable(ex))
            {
                lastHttpError = ex.Message;
                retryLocalOnly = true;
                _log($"{label} listener failed with both localhost and 127.0.0.1 ({ex.Message}); retrying {localPrefix} only");
                try { localListener.Close(); } catch { }
            }
            catch (Exception ex)
            {
                lastHttpError = ex.Message;
                try { localListener.Close(); } catch { }
            }
        }

        if (retryLocalOnly)
        {
            var fallbackListener = new HttpListener();
            fallbackListener.Prefixes.Add(localPrefix);
            try
            {
                fallbackListener.Start();
                started = new ListenerGroup { Http = fallbackListener };
                listeningExternal = false;
                boundPrefix = localPrefix;
                if (isPortal)
                    _log($"{label} listener started on {localPrefix} (strict read-only)");
                return;
            }
            catch (Exception ex)
            {
                lastHttpError = ex.Message;
                try { fallbackListener.Close(); } catch { }
            }
        }

        _log($"{label} HttpListener failed ({lastHttpError}); trying TcpListener fallback on 127.0.0.1:{port}");
        TryStartTcpLocalListener(port, label, isPortal, lastHttpError ?? "HttpListener unavailable",
            out started, out listeningExternal, out usingTcpFallback, out boundPrefix, out var tcpFallbackError);
        if (started is not null)
        {
            // Keep external fallback warning when LAN bind failed; otherwise clear so healthy local fallback isn't shown as broken.
            if (!wantExternal) fallbackError = null;
        }
        else
        {
            fallbackError = tcpFallbackError;
        }
    }

    void TryStartTcpLocalListener(
        int port,
        string label,
        bool isPortal,
        string httpError,
        out ListenerGroup? started,
        out bool listeningExternal,
        out bool usingTcpFallback,
        out string boundPrefix,
        out string? fallbackError)
    {
        TcpListener? ipv4 = null;
        try
        {
            ipv4 = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
            ipv4.Start(64);
        }
        catch (Exception ex)
        {
            try { ipv4?.Stop(); } catch { }
            started = null;
            listeningExternal = false;
            usingTcpFallback = false;
            boundPrefix = "";
            fallbackError = $"{httpError}; tcp-fallback: {ex.Message}";
            _log($"failed to start {label} listener on http://127.0.0.1:{port}/ (http: {httpError}; tcp-fallback: {ex.Message})");
            return;
        }

        var group = new ListenerGroup();
        group.Tcp.Add(ipv4);
        bool hasIpv6 = false;
        TcpListener? ipv6 = null;
        try
        {
            if (Socket.OSSupportsIPv6)
            {
                ipv6 = new TcpListener(IPAddress.IPv6Loopback, port) { ExclusiveAddressUse = true };
                ipv6.Start(64);
                group.Tcp.Add(ipv6);
                hasIpv6 = true;
            }
        }
        catch
        {
            try { ipv6?.Stop(); } catch { }
        }

        started = group;
        listeningExternal = false;
        usingTcpFallback = true;
        boundPrefix = hasIpv6
            ? $"http://localhost:{port}/, http://127.0.0.1:{port}/, http://[::1]:{port}/ (tcp-fallback)"
            : $"http://localhost:{port}/, http://127.0.0.1:{port}/ (tcp-fallback)";
        fallbackError = null;
        _log($"{label} listener started on {boundPrefix}{(isPortal ? " (strict read-only)" : "")}");
    }

    async Task AcceptLoopAsync(ListenerGroup group, HttpListener listener, bool isPortalOnly, CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                var ctx = await listener.GetContextAsync().ConfigureAwait(false);
                if (!DispatchContext(group, isPortalOnly, StudioHttpContext.FromHttpListener(ctx), null))
                {
                    try { ctx.Response.StatusCode = 503; ctx.Response.Close(); }
                    catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { }
                }
            }
            catch (Exception ex) when (stopping.IsCancellationRequested &&
                ex is HttpListenerException or InvalidOperationException or OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _log($"{(isPortalOnly ? "portal" : "web")} listener error: {ex.Message}");
                break;
            }
        }
    }

    async Task AcceptTcpLoopAsync(ListenerGroup group, TcpListener listener, bool isPortalOnly, CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                var client = await listener.AcceptTcpClientAsync(stopping).ConfigureAwait(false);
                if (!DispatchContext(group, isPortalOnly, null, client))
                {
                    if (stopping.IsCancellationRequested) client.Dispose();
                    else await StudioHttpContext.WriteProtocolErrorAsync(client, 503, "Server busy").ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (stopping.IsCancellationRequested &&
                ex is SocketException or InvalidOperationException or OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _log($"{(isPortalOnly ? "portal" : "web")} tcp-fallback listener error: {ex.Message}");
                break;
            }
        }
    }

    bool DispatchContext(ListenerGroup group, bool isPortalOnly, StudioHttpContext? ctx, TcpClient? client)
    {
        lock (_listenerLock)
        {
            if (_disposed != 0 || !ReferenceEquals(isPortalOnly ? _portalGroup : _mainGroup, group) ||
                !group.Slots.Wait(0)) return false;

            RunTracked(group, async stopping =>
            {
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stopping);
                    timeout.CancelAfter(TimeSpan.FromSeconds(45));
                    RequestToken.Value = timeout.Token;
                    using var abort = timeout.Token.Register(Abort);
                    timeout.Token.ThrowIfCancellationRequested();
                    if (client != null)
                    {
                        client.NoDelay = true;
                        ctx = await StudioHttpContext.ParseFromTcpAsync(client, MaxBodyBytes, timeout.Token).ConfigureAwait(false);
                    }
                    if (isPortalOnly) await HandlePortalOnlyRequestAsync(ctx!).ConfigureAwait(false);
                    else await HandleRequestAsync(ctx!).ConfigureAwait(false);
                }
                catch (StudioHttpProtocolException ex) when (client != null && !RequestToken.Value.IsCancellationRequested)
                {
                    await StudioHttpContext.WriteProtocolErrorAsync(client, ex.StatusCode, ex.Message).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException || RequestAborted(ex)) { Abort(); }
                catch
                {
                    Abort();
                    throw;
                }
                finally { group.Slots.Release(); }
            });
            return true;
        }

        void Abort()
        {
            try
            {
                if (client != null) client.Dispose();
                else ctx!.Response.Abort();
            }
            catch (Exception ex) when (ex is SocketException or HttpListenerException or ObjectDisposedException) { }
        }
    }

    static bool RequestAborted(Exception ex) => RequestToken.Value.IsCancellationRequested &&
        ex is OperationCanceledException or ObjectDisposedException or IOException or HttpListenerException or SocketException;

    /// <summary>
    /// Strict read-only handler for the isolated Guest Portal port (default 7076).
    /// POST requests here are stateless.
    /// </summary>
    async Task HandlePortalOnlyRequestAsync(StudioHttpContext ctx)
    {
        try
        {
            string method = ctx.Request.HttpMethod;
            string path = ctx.Request.Url?.AbsolutePath ?? "/";

            if (_moderation?.Store.Damaged == true)
            {
                await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "maintenance" });
                return;
            }
            if (await TryHandleCoreStatusAsync(ctx, method, path).ConfigureAwait(false)) return;
            if (path.StartsWith("/api/filter/", StringComparison.Ordinal)) { await FilterApi(ctx, allowLocalExport: false); return; }
            if (path.StartsWith("/api/trees/", StringComparison.Ordinal))
            {
                if (!await TryHandlePublicTreesAsync(ctx, method, path, portalOnly: true)) await TreeForbidden(ctx);
                return;
            }
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                await WriteJsonAsync(ctx, 403, new { Error = "Forbidden: read-only guest portal" }).ConfigureAwait(false);
                return;
            }

            if (path.StartsWith("/api/loot/bosses/", StringComparison.Ordinal))
            {
                if (path == "/api/loot/bosses/catalog") await WriteBossCatalog(ctx);
                else await WriteJsonAsync(ctx, 403, new { Ok = false, Error = "Forbidden" });
                return;
            }
            if (path == "/api/labyrinth") { await ServeLabyrinth(ctx); return; }
            if (path is "/" or "/portal" or "/portal/")
            {
                if (await TryServeStaticAsync(ctx, "/portal.html").ConfigureAwait(false)) return;
            }
            else if (path is "/portal.css" or "/js/portal-views.js" or "/js/portal-shell.js"
                or "/design.css" or "/js/studio-sprites.js" or "/js/studio-dom.js" or "/js/studio-ui.js"
                or "/js/labyrinth.js" or "/labyrinth.css" or "/filter.css" or "/js/filter.js" or "/patchnotes.css" or "/styles.css" or "/themes.css" or "/js/character-stats.js" or "/js/patchnotes.js" or "/trees.css" or "/js/trees-canvas.js" or "/js/portal.js" or "/js/market-status.js" or "/js/tab-core.js" or "/js/cosmetics-ru.js" or "/js/ui-polish.js" or "/js/theme-manager.js" or "/js/drop-feed-view.js" or "/js/drop-feed-portal.js" or "/js/death-recap-view.js" or "/js/death-recap-portal.js")
            {
                if (await TryServeStaticAsync(ctx, path).ConfigureAwait(false)) return;
            }
            else if (path == "/api/portal/icon")
            {
                await WriteIconAsync(ctx).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/summary")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalSummary(ctx.Request.QueryString["view"])).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/patchnotes")
            {
                bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
                await WritePatchNotesAsync(ctx, ru).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/v14/rules")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalV14RulesPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/v14/variants")
            {
                await WritePortalV14VariantsAsync(ctx).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/v14/seeds")
            {
                await WritePortalV14SeedsAsync(ctx).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/v14/economy")
            {
                await WritePortalV14EconomyAsync(ctx).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/cosmetics/accounts")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalCosmeticsAccountsPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/cosmetics/tracker")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalCosmeticsTrackerPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/crafting")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalCraftingPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/leagues")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalLeaguesPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/difficulty")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalDifficultyPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/challenges")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalChallengesPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/ladder")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalLadderPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/ladder/character")
            {
                var (status, payload) = await BuildPortalLadderCharacterPayload(ctx);
                await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/ladder/pob")
            {
                var (status, payload) = BuildPortalLadderPobPayload(ctx);
                await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/drop-feed")
            {
                await WriteJsonAsync(ctx, 200, BuildPortalDropFeedPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/portal/deaths")
            {
                await WriteDeathsAsync(ctx, true).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/faustus/catalog")
            {
                await WriteJsonAsync(ctx, 200, BuildFaustusCatalogPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/crafting/lab-orb/config")
            {
                await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbConfigPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/crafting/lab-orb/pool")
            {
                await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbPoolPayload(ctx)).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/restored/cadiro-fated/config")
            {
                await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
                return;
            }
            else if (path == "/api/restored/mirage/config")
            {
                await WriteJsonAsync(ctx, 200, BuildMirageRestoredConfigPayload()).ConfigureAwait(false);
                return;
            }

            await WriteJsonAsync(ctx, 403, new { Error = "Forbidden on read-only guest portal port" }).ConfigureAwait(false);
        }
        catch (Exception ex) when (RequestAborted(ex)) { }
        catch (BodyTooLargeException)
        {
            try { await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large" }); } catch { }
        }
        catch (JsonException)
        {
            try { await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_json", Error = "Invalid JSON payload" }).ConfigureAwait(false); } catch { }
        }
        catch (Exception ex) when (ctx.Request.Url?.AbsolutePath.StartsWith("/api/trees/", StringComparison.Ordinal) == true)
        {
            try { await TreeFailure(ctx, ex); } catch { }
        }
        catch (Exception ex)
        {
            _log($"Portal request failed: {ex.GetType().Name}");
            try { await WriteJsonAsync(ctx, 500, new { Ok = false, Code = "portal_failed" }).ConfigureAwait(false); }
            catch { }
        }
    }

    async Task HandleRequestAsync(StudioHttpContext ctx)
    {
        try
        {
            string path = ctx.Request.Url?.AbsolutePath ?? "/";
            string method = ctx.Request.HttpMethod;

            if (path is "/api/labyrinth" or "/js/labyrinth.js" or "/labyrinth.css")
            {
                await WriteJsonAsync(ctx, 403, new { Code = "guest_only" });
                return;
            }
            // Public static files (editor shell, portal.html, css, js)
            if (method == "GET" && !path.StartsWith("/api/", StringComparison.Ordinal))
            {
                if (await TryServeStaticAsync(ctx, path).ConfigureAwait(false))
                    return;
            }

            if (await TryHandleCoreStatusAsync(ctx, method, path).ConfigureAwait(false)) return;

            // Shared stateless filter endpoint for the editor and /portal. Local disk export stays admin-only behind auth.
            if (path.StartsWith("/api/filter/", StringComparison.Ordinal) && path != "/api/filter/export-local")
            {
                await FilterApi(ctx, allowLocalExport: false);
                return;
            }

            if (_moderation?.Store.Damaged == true && path.StartsWith("/api/portal/", StringComparison.Ordinal))
            {
                await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "maintenance" });
                return;
            }
            // Public auth & guest portal endpoints (no password required)
            if (await TryHandlePublicAccessAndPortalApiAsync(ctx, method, path).ConfigureAwait(false))
                return;

            // Everything else under /api/* requires admin authorization
            bool saveStates = path == "/api/save-states" || path.StartsWith("/api/save-states/", StringComparison.Ordinal);
            bool sandbox = path == "/api/sandbox" || path.StartsWith("/api/sandbox/", StringComparison.Ordinal);
            if (sandbox || saveStates || path is "/api/spectres" or "/api/tree-multipliers" || path.StartsWith("/api/v14/deposit/", StringComparison.Ordinal))
                ctx.Response.Headers["Cache-Control"] = "no-store";
            var (authorized, isLocal, externalNoPass) = CheckAuthorization(ctx);
            if (sandbox && !SandboxLocal(ctx) || saveStates && (_port != 7075 || !isLocal || ctx.Request.Headers["X-BS-SaveStates"] != "1"))
            {
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "forbidden" });
                return;
            }
            if (!authorized)
            {
                if (externalNoPass)
                {
                    await WriteJsonAsync(ctx, 403, new
                    {
                        Error = "Set an admin password locally before opening the editor from another device.",
                        Code = "password_required_external",
                        AuthRequired = true,
                    }).ConfigureAwait(false);
                }
                else
                {
                    await WriteJsonAsync(ctx, 401, new
                    {
                        Error = "Authentication required",
                        Code = "auth_required",
                        AuthRequired = true,
                        IsLocal = isLocal,
                    }).ConfigureAwait(false);
                }
                return;
            }

            bool mutation = TryGetRevisionMutationMeta(method, path, out var revMeta);
            bool skipRevision = mutation
                && string.Equals(ctx.Request.Headers["X-BS-Skip-Revision"]?.Trim(), "1", StringComparison.Ordinal);
            bool serialize = sandbox || saveStates || mutation || path is "/api/revisions/restore" or "/api/revisions/commit"
                || method == "POST" && path.StartsWith("/api/access/stash/", StringComparison.Ordinal)
                || (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase) && path.StartsWith("/api/v14/", StringComparison.Ordinal));
            if (serialize) await _mutationGate.WaitAsync(RequestToken.Value).ConfigureAwait(false);
            try
            {
                if (mutation)
                {
                    long before = _state.Version;
                    bool handledRevision = false;
                    var baselineFiles = path != "/api/profiles/apply" && _revisions.IsEmpty ? _revisions.CaptureFilesInMemory() : null;
                    int baselineEdits = baselineFiles is not null ? _revisions.CaptureCurrentActiveEditsCount() : 0;
                    BeforeSendResponse.Value = status =>
                    {
                        if (handledRevision || status is < 200 or >= 300 ||
                            (path is "/api/presets/import" or "/api/polish" or "/api/spectres" or "/api/tree-multipliers" or "/api/save-states/config" or "/api/sandbox/withdraw/config" or "/api/sandbox/tools/config" && _state.Version == before)) return;
                        handledRevision = true;
                        try
                        {
                            if (baselineFiles is not null)
                                _revisions.RecordBaselineIfEmpty(baselineFiles, baselineEdits);
                            if (!skipRevision)
                                _revisions.RecordSnapshot(revMeta.Section, revMeta.Reason, isSafety: false);
                        }
                        catch (Exception ex)
                        {
                            _log($"[revisions] snapshot recording failed ({revMeta.Section}/{revMeta.Reason}): {ex.Message}");
                        }
                    };
                }
                if (sandbox) await HandleSandboxAsync(ctx, method, path);
                else if (saveStates) await HandleSaveStatesAsync(ctx, method, path);
                else await DispatchAdminApiAsync(ctx, method, path).ConfigureAwait(false);
            }
            catch (TreeLockoutException ex)
            {
                ctx.Response.Headers["Cache-Control"] = "no-store";
                if (IsLocalRequest(ctx))
                    await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "lockout", ex.Report.Issues });
                else await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "lockout" });
            }
            catch (InvalidDataException ex) when (ex.Message is "jewel_owner" or "jewel_tree" or "jewel_api" or
                "affix_owner" or "attribute_owner" or "foulborn_owner" or "foulborn_api" or "itemforge_owner" or "pool_owner")
            {
                await WriteJsonAsync(ctx, 409, new { Ok = false, Code = ex.Message });
            }
            finally
            {
                BeforeSendResponse.Value = null;
                if (serialize) _mutationGate.Release();
            }
        }
        catch (Exception ex) when (RequestAborted(ex)) { }
        catch (BodyTooLargeException)
        {
            try { await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large" }); } catch { }
        }
        catch (JsonException)
        {
            try { await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_json", Error = "Invalid JSON payload" }).ConfigureAwait(false); } catch { }
        }
        catch (Exception ex) when (ctx.Request.Url?.AbsolutePath.StartsWith("/api/trees/", StringComparison.Ordinal) == true)
        {
            try { await TreeFailure(ctx, ex); } catch { }
        }
        catch (BalanceSaveException ex)
        {
            try { await WriteJsonAsync(ctx, 500, new { Ok = false, Code = "save_failed", Error = ex.Message }).ConfigureAwait(false); }
            catch { }
        }
        catch (Exception ex)
        {
            try { await WriteJsonAsync(ctx, 500, new { Ok = false, Error = ex.Message }).ConfigureAwait(false); }
            catch { }
        }
    }

    async Task DispatchAdminApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path.StartsWith("/api/trees/", StringComparison.Ordinal))
        {
            await HandleTreesAdminAsync(ctx, method, path);
            return;
        }
        if (path.StartsWith("/api/builder/", StringComparison.Ordinal))
        {
            await BuilderApi(ctx, Builder, _ladderService);
            return;
        }
        if (await TryHandleLiveOpsAsync(ctx, method, path)) return;
        if (path == "/api/tree-multipliers") { await HandleTreeMultipliersAsync(ctx, method); return; }
        if (path == "/api/spectres") { await HandleSpectresAsync(ctx, method); return; }
        if (await TryHandleAutomationAsync(ctx, method, path)) return;
        if (await TryHandleItemRulesAsync(ctx, method, path)) return;
        if (await TryHandleAdminFeaturesAsync(ctx, method, path)) return;
        if (path == "/api/polish") { await HandlePolishAsync(ctx, method); return; }
        if (await TryHandleTargetedDropsAsync(ctx, method, path)) return;
        if (await TryHandleLootAnalysisAsync(ctx, method, path)) return;
        if (await TryHandleAccessAdminApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleRevisionsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleStashAdminApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleGemsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleUniquesApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (path.StartsWith("/api/affliction/", StringComparison.Ordinal)
            && await TryHandleAfflictionApiAsync(ctx, method, path, _state, AfflictionEngine.External).ConfigureAwait(false)) return;
        if (await TryHandleCadiroFatedApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleMirageRestoredApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleIdolsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        // These writers share the batch baseline and are serialized by _mutationGate.
        if (method == "POST" && path is ("/api/loot/item/save" or "/api/loot/unique/save" or "/api/loot/unique/apply-global"
            or "/api/loot/bosses/save" or "/api/loot/bosses/reset" or "/api/loot/reset")
            && ctx.Request.Headers["X-BS-Loot-Stamp"] is { Length: > 0 } stamp && stamp != LootStamp(_state.Current.Loot))
        {
            await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "loot_conflict" });
            return;
        }
        if (path.StartsWith("/api/loot/bosses/", StringComparison.Ordinal)) { await BossLootApi(ctx, method, path); return; }
        if (await TryHandleLootApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (path == "/api/filter/export-local") { await FilterApi(ctx, allowLocalExport: true); return; }
        if (await TryHandleExcitingApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleGambaApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleCurrencyExchangeApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleCosmeticsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleCraftingApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleLabEnchantOrbApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleLeaguesApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleDifficultyApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleFastCampaignApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleSkipCampaignApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleConvenienceApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleChatApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleDropFeedApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleDeathRecapApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleChallengesApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleLadderApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleConsoleApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleModerationApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandlePresetsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleV14AdminApiAsync(ctx, method, path).ConfigureAwait(false)) return;

        await WriteJsonAsync(ctx, 404, new { Error = "Not found" }).ConfigureAwait(false);
    }

    (bool Authorized, bool IsLocal, bool ExternalLockedNoPassword) CheckAuthorization(StudioHttpContext ctx)
    {
        bool isLocal = IsLocalRequest(ctx);
        var cfg = _access.Current;

        if (!cfg.HasPassword)
        {
            if (isLocal) return (true, true, false);
            return (false, false, true);
        }

        if (isLocal && cfg.BypassPasswordOnLocalhost)
            return (true, true, false);

        string? token = GetSessionCookie(ctx);
        bool valid = _access.ValidateSession(token);
        return (valid, isLocal, false);
    }

    static bool IsLocalRequest(StudioHttpContext ctx)
    {
        var ip = ctx.Request.RemoteEndPoint?.Address;
        if (ip is null) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4())) return true;
        return false;
    }

    static string? GetSessionCookie(StudioHttpContext ctx)
    {
        var cookie = ctx.Request.Cookies[AccessControl.SessionCookieName];
        if (cookie is not null && !string.IsNullOrWhiteSpace(cookie.Value))
            return cookie.Value;

        string? raw = ctx.Request.Headers["Cookie"];
        if (string.IsNullOrWhiteSpace(raw)) return null;
        foreach (string part in raw.Split(';'))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0) continue;
            string name = part[..eq].Trim();
            if (string.Equals(name, AccessControl.SessionCookieName, StringComparison.Ordinal))
                return part[(eq + 1)..].Trim();
        }
        return null;
    }

    static List<string> DetectLocalIpv4Addresses()
    {
        var result = new List<string>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var props = ni.GetIPProperties();
                foreach (var ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    string ip = ua.Address.ToString();
                    if (ip.StartsWith("169.254.", StringComparison.Ordinal)) continue;
                    if (!result.Contains(ip, StringComparer.Ordinal))
                        result.Add(ip);
                }
            }
        }
        catch { }
        return result;
    }

    readonly object staticGate = new();
    readonly Dictionary<(string Path, bool Admin), (DateTime Time, long Size, byte[] Bytes, string Tag)> files = new();

    async Task<bool> TryServeStaticAsync(StudioHttpContext ctx, string path)
    {
        string rel = path switch
        {
            "/" => "index.html",
            "/portal" or "/portal/" => "portal.html",
            _ => path.TrimStart('/'),
        };
        if (rel.Contains("..", StringComparison.Ordinal) || rel.IndexOfAny(['\\', '\0']) >= 0)
            return false;

        string full = Path.GetFullPath(Path.Combine(_webRoot, rel.Replace('/', Path.DirectorySeparatorChar)));
        var relative = Path.GetRelativePath(_webRoot, full);
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(full))
            return false;

        string contentType = Path.GetExtension(full).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            _ => "application/octet-stream",
        };

        bool admin = rel == "portal.html" && ctx.Request.LocalEndPoint?.Port == _port;
        var key = (full, admin);
        byte[] bytes;
        string tag;
        lock (staticGate)
        {
            var info = new FileInfo(full);
            if (!files.TryGetValue(key, out var entry) || entry.Time != info.LastWriteTimeUtc || entry.Size != info.Length)
            {
                bytes = File.ReadAllBytes(full);
                if (admin)
                    bytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes)
                        .Replace("<script src=\"/js/labyrinth.js\"></script>", "")
                        .Replace("<link rel=\"stylesheet\" href=\"/labyrinth.css\">", ""));
                tag = "W/\"" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) + "\"";
                if (files.Count >= 256) files.Clear();
                files[key] = (info.LastWriteTimeUtc, info.Length, bytes, tag);
            }
            else (bytes, tag) = (entry.Bytes, entry.Tag);
        }
        ctx.Response.Headers["ETag"] = tag;
        ctx.Response.Headers["Cache-Control"] = "private, no-cache";
        ctx.Response.Headers["Vary"] = "Accept-Encoding";
        if (ctx.Request.Headers["If-None-Match"]?.Split(',', StringSplitOptions.TrimEntries)
            .Any(t => t == "*" || t == tag || t == tag[2..]) == true)
        {
            ctx.Response.StatusCode = 304;
            ctx.Response.Close();
        }
        else await WriteResponseAsync(ctx, 200, contentType, bytes).ConfigureAwait(false);
        return true;
    }

    static async Task<T?> ReadJsonAsync<T>(StudioHttpContext ctx)
    {
        if (ctx.Request.ContentLength64 > MaxBodyBytes) throw new BodyTooLargeException();
        using var body = new MemoryStream();
        var buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(16384);
        try
        {
            int count;
            while ((count = await ctx.Request.InputStream.ReadAsync(buffer.AsMemory(), RequestToken.Value).ConfigureAwait(false)) > 0)
            {
                if (body.Length + count > MaxBodyBytes) throw new BodyTooLargeException();
                body.Write(buffer, 0, count);
            }
            return body.Length == 0 ? default : JsonSerializer.Deserialize<T>(body.GetBuffer().AsSpan(0, (int)body.Length), JsonOptions);
        }
        finally { System.Buffers.ArrayPool<byte>.Shared.Return(buffer, clearArray: true); }
    }

    async Task WriteIconAsync(StudioHttpContext ctx)
    {
        string? art = IconCatalog.NormalizeArt(ctx.Request.QueryString["art"]);
        var (status, png) = await IconCatalog.GetPngAsync(art).ConfigureAwait(false);
        if (png is null && art is not null)
            png = await _sprites.ReadAsync(art).ConfigureAwait(false);
        // An explicit image request can opt into a neutral local glyph. Keep normal API errors intact.
        if (png is null && status == 404 && ctx.Request.QueryString["fallback"] == "1")
        {
            await WriteResponseAsync(ctx, 200, "image/svg+xml",
                """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32" fill="none" stroke="silver" stroke-width="2"><path d="m16 3 11 11-11 15L5 14Zm-11 11h22M16 3l-5 11 5 15 5-15Z"/></svg>""").ConfigureAwait(false);
            return;
        }
        if (png is null)
        {
            await WriteJsonAsync(ctx, status, new { Error = status == 400 ? "Invalid art path" : "Icon not available" }).ConfigureAwait(false);
            return;
        }
        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = "image/png";
        ctx.Response.ContentLength64 = png.Length;
        ctx.Response.Headers["Cache-Control"] = "public, max-age=3600, must-revalidate";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        await ctx.Response.OutputStream.WriteAsync(png, RequestToken.Value).ConfigureAwait(false);
        ctx.Response.Close();
    }

    static Task WriteJsonAsync<T>(StudioHttpContext ctx, int status, T payload)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        return WriteResponseAsync(ctx, status, "application/json; charset=utf-8", WithResultFlag(bytes, status is >= 200 and < 300));
    }

    static byte[] WithResultFlag(byte[] bytes, bool success)
    {
        if (bytes.Length < 2 || bytes[0] != '{') return bytes;
        var reader = new Utf8JsonReader(bytes);
        reader.Read();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("ok"u8)) return bytes;
            reader.Read();
            reader.Skip();
        }
        ReadOnlySpan<byte> flag = success ? "{\"ok\":true,"u8 : "{\"ok\":false,"u8;
        if (bytes.Length == 2) flag = flag[..^1];
        var result = new byte[flag.Length + bytes.Length - 1];
        flag.CopyTo(result);
        bytes.AsSpan(1).CopyTo(result.AsSpan(flag.Length));
        return result;
    }

    static Task WriteResponseAsync(StudioHttpContext ctx, int status, string contentType, string body) =>
        WriteResponseAsync(ctx, status, contentType, Encoding.UTF8.GetBytes(body));

    internal sealed class CachedJson(byte[] body)
    {
        internal byte[] Body => body;
        readonly Lazy<byte[]> _gzip = new(() =>
        {
            using var stream = new MemoryStream();
            using (var zip = new GZipStream(stream, CompressionLevel.Fastest, true)) zip.Write(body);
            return stream.ToArray();
        });
        internal byte[] Gzip => _gzip.Value;
        internal Task Send(StudioHttpContext ctx) => WriteResponseAsync(ctx, 200, "application/json; charset=utf-8", Body, this);
    }

    internal static async Task WriteResponseAsync(StudioHttpContext ctx, int status, string contentType, byte[] bytes, CachedJson? cached = null)
    {
        BeforeSendResponse.Value?.Invoke(status);
        var token = RequestToken.Value;
        token.ThrowIfCancellationRequested();
        var response = ctx.Response;
        response.StatusCode = status;
        response.ContentType = contentType;
        response.Headers["Cache-Control"] ??= "no-store";
        if (bytes.Length >= 1024 && (contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || contentType.Split(';')[0] is "application/json" or "application/javascript" or "image/svg+xml"))
        {
            response.Headers["Vary"] = "Accept-Encoding";
            if (System.Net.Http.Headers.StringWithQualityHeaderValue.TryParse(
                ctx.Request.Headers["Accept-Encoding"]?.Split(',').FirstOrDefault(v =>
                    v.Split(';')[0].Trim().Equals("gzip", StringComparison.OrdinalIgnoreCase)), out var gzip)
                && (gzip.Quality ?? 1) > 0)
            {
                if (cached is not null)
                {
                    var compressed = cached.Gzip;
                    response.Headers["Content-Encoding"] = "gzip";
                    response.ContentLength64 = compressed.Length;
                    await response.OutputStream.WriteAsync(compressed, token).ConfigureAwait(false);
                    response.Close();
                    return;
                }
                using var buffer = new MemoryStream();
                using (var compressor = new GZipStream(buffer, CompressionLevel.Fastest, true))
                    compressor.Write(bytes);
                response.Headers["Content-Encoding"] = "gzip";
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), token).ConfigureAwait(false);
                response.Close();
                return;
            }
        }
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, token).ConfigureAwait(false);
        ctx.Response.Close();
    }

    internal bool IsPlayerPublicationEnabled() => _state.Current.Ladder.Enabled;

    internal bool IsAccountPubliclyVisible(string? account)
    {
        if (!IsPlayerPublicationEnabled()) return false;
        if (string.IsNullOrWhiteSpace(account)) return false;
        string clean = account.Trim();
        if (_state.Current.EffectiveSandbox.PrivateAccount(clean) || _moderation?.IsAccountHiddenFromPortal(clean) == true) return false;
        var hidden = _state.Current.Ladder.HideAccounts;
        if (hidden is { Count: > 0 } && hidden.Any(h => string.Equals(h, clean, StringComparison.OrdinalIgnoreCase)))
            return false;
        return true;
    }

    internal List<string> FilterPublicAccounts(IEnumerable<string> accounts)
    {
        if (!IsPlayerPublicationEnabled()) return [];
        var hidden = _state.Current.Ladder.HideAccounts is { Count: > 0 } h
            ? new HashSet<string>(h, StringComparer.OrdinalIgnoreCase)
            : null;
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in accounts)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string clean = raw.Trim();
            if (!seen.Add(clean)) continue;
            if (hidden is not null && hidden.Contains(clean)) continue;
            if (_state.Current.EffectiveSandbox.PrivateAccount(clean) || _moderation?.IsAccountHiddenFromPortal(clean) == true) continue;
            result.Add(clean);
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    public void Dispose()
    {
        Task drained;
        lock (_listenerLock)
        {
            if (_disposed != 0) return;
            Volatile.Write(ref _disposed, 1);
            _stoppingRegistration.Unregister();
            _stoppingRegistration = default;
            Retire(ref _mainGroup);
            Retire(ref _portalGroup);
            _listeningExternal = _portalListeningExternal = false;
            _boundPrefix = _portalBoundPrefix = "";
            _portalBoundPort = 0;
            _portalRunning = false;
            _usingTcpFallback = false;
            _portalUsingTcpFallback = false;
            drained = _draining;
        }
        // Handlers can reconfigure the listeners themselves. Never block them on
        // _listenerLock. If one outlives the grace period, it still owns its resources.
        if (!FinishShutdownAsync(drained).Wait(TimeSpan.FromSeconds(3)))
            _log("HTTP shutdown timed out waiting for active requests.");
    }

    async Task FinishShutdownAsync(Task drained)
    {
        try { await drained.ConfigureAwait(false); }
        catch (Exception ex) { _log($"HTTP shutdown: {ex.GetType().Name}"); }
        finally
        {
            _saveStates.Dispose();
            _ops.Dispose();
            _mutationGate.Dispose();
        }
    }
}
