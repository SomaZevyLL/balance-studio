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

    HttpListener? _listener;
    HttpListener? _portalListener;
    CancellationToken _stopping;
    bool _listeningExternal;
    string _boundPrefix = "";
    string? _listenerFallbackError;
    bool _portalRunning;
    bool _portalListeningExternal;
    string _portalBoundPrefix = "";
    string? _portalFallbackError;
    int _portalBoundPort;
    int _disposed;
    readonly SemaphoreSlim _mutationGate = new(1, 1);
    readonly HashSet<Task> _active = [];
    readonly CancellationTokenSource _shutdown = new();
    static readonly AsyncLocal<CancellationToken> RequestToken = new();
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
        CadiroFatedEngine? cadiroFated = null)
    {
        _port = port;
        _webRoot = Path.GetFullPath(Path.Combine(modFolder, "Web"));
        _state = state;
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

    public string NetshUrlAclCommand => $"netsh http add urlacl url=http://+:{_port}/ user=Everyone";
    public string PortalNetshUrlAclCommand(int portalPort) => $"netsh http add urlacl url=http://+:{portalPort}/ user=Everyone";

    public void Start(CancellationToken stopping)
    {
        _stopping = stopping;
        stopping.Register(Dispose);
        var cfg = _access.Current;
        ApplyListenerMode(cfg.ListenExternal, cfg.PortalPortEnabled, cfg.PortalPort);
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
            bool restartAdmin = !keepAdmin || _listener?.IsListening != true;
            var old = restartAdmin ? Interlocked.Exchange(ref _listener, null) : null;
            if (old is not null)
            {
                try { old.Stop(); } catch { }
                try { old.Close(); } catch { }
            }
            var oldPortal = Interlocked.Exchange(ref _portalListener, null);
            if (oldPortal is not null)
            {
                try { oldPortal.Stop(); } catch { }
                try { oldPortal.Close(); } catch { }
            }

            if (restartAdmin) _listenerFallbackError = null;
            _portalRunning = false;
            _portalListeningExternal = false;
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
                    out var mainListener,
                    out _listeningExternal,
                    out _boundPrefix,
                    out _listenerFallbackError);
                _listener = mainListener;
                if (mainListener is not null)
                    _ = Task.Run(() => AcceptLoopAsync(mainListener, isPortalOnly: false, _stopping), CancellationToken.None);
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
                        out var pListener,
                        out _portalListeningExternal,
                        out _portalBoundPrefix,
                        out _portalFallbackError);
                    _portalListener = pListener;
                    _portalRunning = pListener is not null;
                    if (pListener is not null)
                        _ = Task.Run(() => AcceptLoopAsync(pListener, isPortalOnly: true, _stopping), CancellationToken.None);
                }
            }

            return (_listeningExternal, _boundPrefix, _listenerFallbackError);
        }
    }

    void StartOneListener(
        int port,
        bool wantExternal,
        bool isPortal,
        out HttpListener? started,
        out bool listeningExternal,
        out string boundPrefix,
        out string? fallbackError)
    {
        string label = isPortal ? "guest portal" : "web editor";
        fallbackError = null;

        if (wantExternal)
        {
            string extPrefix = $"http://+:{port}/";
            var extListener = new HttpListener();
            extListener.Prefixes.Add(extPrefix);
            try
            {
                extListener.Start();
                started = extListener;
                listeningExternal = true;
                boundPrefix = extPrefix;
                _log($"{label} listener started on {extPrefix} (LAN / VPN enabled)");
                return;
            }
            catch (Exception ex)
            {
                fallbackError = ex.Message;
                _log($"external {label} listener ({extPrefix}) failed ({ex.Message}); falling back to localhost. Hint: netsh http add urlacl url=http://+:{port}/ user=Everyone");
                try { extListener.Close(); } catch { }
            }
        }

        string localPrefix = $"http://localhost:{port}/";
        string ipPrefix = $"http://127.0.0.1:{port}/";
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
            started = localListener;
            listeningExternal = false;
            boundPrefix = addedIp ? $"{localPrefix}, {ipPrefix}" : localPrefix;
            if (isPortal)
                _log($"{label} listener started on {boundPrefix} (strict read-only)");
            return;
        }
        catch (Exception ex) when (addedIp)
        {
            _log($"{label} listener failed with both localhost and 127.0.0.1 ({ex.Message}); retrying {localPrefix} only");
            try { localListener.Close(); } catch { }
        }
        catch (Exception ex)
        {
            started = null;
            listeningExternal = false;
            boundPrefix = "";
            fallbackError = ex.Message;
            _log($"failed to start {label} listener on {localPrefix}: {ex.Message}");
            try { localListener.Close(); } catch { }
            return;
        }

        var fallbackListener = new HttpListener();
        fallbackListener.Prefixes.Add(localPrefix);
        try
        {
            fallbackListener.Start();
            started = fallbackListener;
            listeningExternal = false;
            boundPrefix = localPrefix;
            if (isPortal)
                _log($"{label} listener started on {localPrefix} (strict read-only)");
        }
        catch (Exception ex)
        {
            started = null;
            listeningExternal = false;
            boundPrefix = "";
            fallbackError = ex.Message;
            _log($"failed to start {label} listener on {localPrefix}: {ex.Message}");
            try { fallbackListener.Close(); } catch { }
        }
    }

    async Task AcceptLoopAsync(HttpListener listener, bool isPortalOnly, CancellationToken stopping)
    {
        var slots = new SemaphoreSlim(16, 16);
        while (!stopping.IsCancellationRequested
            && Volatile.Read(ref _disposed) == 0
            && ReferenceEquals(isPortalOnly ? _portalListener : _listener, listener))
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (HttpListenerException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _log($"{(isPortalOnly ? "portal" : "web")} listener error: {ex.Message}");
                break;
            }

            lock (_active)
            {
                if (_disposed != 0 || !slots.Wait(0))
                {
                    try { ctx.Response.StatusCode = 503; ctx.Response.Close(); } catch { }
                    continue;
                }
                var task = Task.Run(async () =>
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stopping, _shutdown.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(45));
                    RequestToken.Value = timeout.Token;
                    using var abort = timeout.Token.Register(() => { try { ctx.Response.Abort(); } catch { } });
                    try
                    {
                        if (isPortalOnly) await HandlePortalOnlyRequestAsync(ctx).ConfigureAwait(false);
                        else await HandleRequestAsync(ctx).ConfigureAwait(false);
                    }
                    finally { slots.Release(); }
                });
                _active.Add(task);
                _ = task.ContinueWith(t =>
                {
                    lock (_active) _active.Remove(t);
                    if (t.Exception != null) _log($"HTTP handler failed: {t.Exception.GetBaseException().GetType().Name}");
                }, TaskScheduler.Default);
            }
        }
    }

    /// <summary>
    /// Strict read-only handler for the isolated Guest Portal port (default 7076).
    /// POST requests here are stateless.
    /// </summary>
    async Task HandlePortalOnlyRequestAsync(HttpListenerContext ctx)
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
            if (path.StartsWith("/api/filter/", StringComparison.Ordinal)) { await FilterApi(ctx); return; }
            if (path.StartsWith("/api/trees/", StringComparison.Ordinal))
            {
                if (!await TryHandlePublicTreesAsync(ctx, method, path)) await TreeForbidden(ctx);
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
            else if (path is "/js/labyrinth.js" or "/labyrinth.css" or "/filter.css" or "/js/filter.js" or "/patchnotes.css" or "/styles.css" or "/js/character-stats.js" or "/js/patchnotes.js" or "/trees.css" or "/js/trees-canvas.js" or "/js/portal.js" or "/js/tab-core.js" or "/js/cosmetics-ru.js" or "/js/ui-polish.js" or "/js/drop-feed-portal.js" or "/js/death-recap-portal.js")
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
                var (status, payload) = BuildPortalLadderCharacterPayload(ctx);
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
                await WriteJsonAsync(ctx, 200, BuildPortalDeathsPayload(ctx)).ConfigureAwait(false);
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

            await WriteJsonAsync(ctx, 403, new { Error = "Forbidden on read-only guest portal port" }).ConfigureAwait(false);
        }
        catch (BodyTooLargeException)
        {
            try { await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large" }); } catch { }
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

    async Task HandleRequestAsync(HttpListenerContext ctx)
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

            // Shared stateless filter endpoint for the editor and /portal.
            if (path.StartsWith("/api/filter/", StringComparison.Ordinal)) { await FilterApi(ctx); return; }

            if (_moderation?.Store.Damaged == true && path.StartsWith("/api/portal/", StringComparison.Ordinal))
            {
                await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "maintenance" });
                return;
            }
            // Public auth & guest portal endpoints (no password required)
            if (await TryHandlePublicAccessAndPortalApiAsync(ctx, method, path).ConfigureAwait(false))
                return;

            // Everything else under /api/* requires admin authorization
            var (authorized, isLocal, externalNoPass) = CheckAuthorization(ctx);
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
            bool serialize = mutation || path == "/api/revisions/restore";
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
                            (path == "/api/presets/import" && _state.Version == before)) return;
                        handledRevision = true;
                        if (baselineFiles is not null)
                            _revisions.RecordBaselineIfEmpty(baselineFiles, baselineEdits);
                        _revisions.RecordSnapshot(revMeta.Section, revMeta.Reason, isSafety: false);
                    };
                }
                await DispatchAdminApiAsync(ctx, method, path).ConfigureAwait(false);
            }
            finally
            {
                BeforeSendResponse.Value = null;
                if (serialize) _mutationGate.Release();
            }
        }
        catch (BodyTooLargeException)
        {
            try { await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large" }); } catch { }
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

    async Task DispatchAdminApiAsync(HttpListenerContext ctx, string method, string path)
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
        if (await TryHandleAccessAdminApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleRevisionsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleStashAdminApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleGemsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleUniquesApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (path.StartsWith("/api/affliction/", StringComparison.Ordinal)
            && await TryHandleAfflictionApiAsync(ctx, method, path, _state, AfflictionEngine.External).ConfigureAwait(false)) return;
        if (await TryHandleCadiroFatedApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (await TryHandleIdolsApiAsync(ctx, method, path).ConfigureAwait(false)) return;
        if (path.StartsWith("/api/loot/bosses/", StringComparison.Ordinal)) { await BossLootApi(ctx, method, path); return; }
        if (await TryHandleLootApiAsync(ctx, method, path).ConfigureAwait(false)) return;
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

        await WriteJsonAsync(ctx, 404, new { Error = "Not found" }).ConfigureAwait(false);
    }

    (bool Authorized, bool IsLocal, bool ExternalLockedNoPassword) CheckAuthorization(HttpListenerContext ctx)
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

    static bool IsLocalRequest(HttpListenerContext ctx)
    {
        var ip = ctx.Request.RemoteEndPoint?.Address;
        if (ip is null) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4())) return true;
        return false;
    }

    static string? GetSessionCookie(HttpListenerContext ctx)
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

    async Task<bool> TryServeStaticAsync(HttpListenerContext ctx, string path)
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

    static async Task<T?> ReadJsonAsync<T>(HttpListenerContext ctx)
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

    static async Task WriteIconAsync(HttpListenerContext ctx)
    {
        var (status, png) = await IconCatalog.GetPngAsync(ctx.Request.QueryString["art"]).ConfigureAwait(false);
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
        await ctx.Response.OutputStream.WriteAsync(png).ConfigureAwait(false);
        ctx.Response.Close();
    }

    static Task WriteJsonAsync<T>(HttpListenerContext ctx, int status, T payload)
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

    static Task WriteResponseAsync(HttpListenerContext ctx, int status, string contentType, string body) =>
        WriteResponseAsync(ctx, status, contentType, Encoding.UTF8.GetBytes(body));

    internal static async Task WriteResponseAsync(HttpListenerContext ctx, int status, string contentType, byte[] bytes)
    {
        BeforeSendResponse.Value?.Invoke(status);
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
                using var buffer = new MemoryStream();
                using (var compressor = new GZipStream(buffer, CompressionLevel.Fastest, true))
                    compressor.Write(bytes);
                response.Headers["Content-Encoding"] = "gzip";
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer.GetBuffer().AsMemory(0, (int)buffer.Length)).ConfigureAwait(false);
                response.Close();
                return;
            }
        }
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
        ctx.Response.Close();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _shutdown.Cancel();
        var listener = Interlocked.Exchange(ref _listener, null);
        if (listener is not null)
        {
            try { listener.Stop(); } catch { }
            try { listener.Close(); } catch { }
        }
        var portal = Interlocked.Exchange(ref _portalListener, null);
        if (portal is not null)
        {
            try { portal.Stop(); } catch { }
            try { portal.Close(); } catch { }
        }
        Task[] pending;
        lock (_active) pending = [.. _active];
        try { Task.WhenAll(pending).GetAwaiter().GetResult(); }
        catch (Exception ex) { _log($"HTTP shutdown: {ex.GetType().Name}"); }
        _shutdown.Dispose();
        _mutationGate.Dispose();
    }
}
