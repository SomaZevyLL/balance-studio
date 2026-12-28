using System.Diagnostics;
using System.Globalization;

namespace BalanceStudio;

public sealed record SeedStatDto(string Label, int Value);

public sealed record SeedRowDto(
    string Name,
    int Node,
    bool Replaces,
    SeedStatDto[] Stats,
    bool Conditional = true);

public sealed record SeedCalcOutcome(
    int Status,
    string? ErrorCode,
    string? ErrorMessage,
    int Version,
    string JewelName,
    int Seed,
    int Node,
    string? NodeName,
    bool PathDependent,
    string? Note,
    SeedRowDto[] Rows)
{
    public bool Ok => Status == 200;

    public static SeedCalcOutcome Error(int status, string code, string message) =>
        new(status, code, message, 0, "", 0, 0, null, false, null, []);
}

/// <summary>
/// V14-31 Abyss Historic jewels (versions 7..11) single-node seed calculator (R-profile section <c>"seeds"</c>).
/// Computes <see cref="TimelessJewelEngine.Alternate"/> lazily using one cached <see cref="TimelessJewelEngine"/> per revision,
/// never enumerates seeds in bulk, enforces a 10 calculations/sec per-session rate limit (429),
/// always marks results as conditional ("If affected") and flags v11 as path-dependent,
/// and releases cached data on <see cref="Dispose"/>.
/// </summary>
public sealed class SeedsEngine : IDisposable
{
    public const string SectionSlug = "seeds";
    public const int MinVersion = 7;
    public const int MaxVersion = 11;
    public const int DefaultVersion = 7;
    public const int MinSeed = 100;
    public const int MaxSeed = 8000;
    public const int DefaultSeed = 100;
    public const int MinNode = 1;
    public const int MaxNode = ushort.MaxValue;
    public const int ConquerorIndex = 1;
    public const int MaxCalculationsPerSecond = 10;
    const int MaxTrackedSessions = 256;

    readonly StatDescriptionFormatter? _formatter;
    readonly Action<string> _log;
    readonly object _gate = new();
    readonly object _engineLock = new();
    readonly object _rateLock = new();
    readonly Dictionary<string, Queue<long>> _sessionWindows = new(StringComparer.Ordinal);

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    CachedTimelessEngine? _cachedEngine;
    int _disposed;

    internal Func<long>? ClockTimestampProvider { get; set; }
    internal long ClockFrequency => ClockTimestampProvider is not null ? 1000L : Stopwatch.Frequency;

    public SeedsEngine(StatDescriptionFormatter? formatter, Action<string> log)
    {
        _formatter = formatter;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    internal int EngineBuildCount { get; private set; }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(SeedsEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachSeeds(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = SectionSlug,
        ParentTab = "idols",
        TargetKey = "v1431",
        TitleRu = "Самоцветы Бездны",
        TitleEn = "Abyss jewels",
        Kind = V14SheetKind.R,
        IsPrivate = false,
        PublishRules = false,
        HandleReadAsync = (ctx, _) => Task.FromResult(WebEditorServer.HandleV14SeedsRead(ctx, this, isPortal: false)),
    };

    public static string LocalizedJewelName(int version, string? englishName, bool ru) =>
        ru
            ? $"Самоцвет Бездны №{version}"
            : !string.IsNullOrWhiteSpace(englishName)
                ? englishName.Trim()
                : version switch
                {
                    7 => "Festering Vengeance",
                    8 => "Extinguishing Grasp",
                    9 => "Baleful Dominion",
                    10 => "Destructive Aspiration",
                    11 => "Reclaimed Malevolence",
                    _ => $"Abyss Jewel #{version}",
                };

    public SeedCalcOutcome Calculate(int version, int seed, ushort nodeId, bool ru, string sessionKey)
    {
        if (IsDisposed)
            return SeedCalcOutcome.Error(503, "unavailable", "Abyss jewel calculator is unavailable.");

        if (version < MinVersion || version > MaxVersion)
            return SeedCalcOutcome.Error(422, "range", $"Version must be between {MinVersion} and {MaxVersion}.");

        if (seed < MinSeed || seed > MaxSeed)
            return SeedCalcOutcome.Error(422, "range", $"Seed must be between {MinSeed} and {MaxSeed}.");

        if (nodeId < MinNode)
            return SeedCalcOutcome.Error(422, "range", $"Node must be between {MinNode} and {MaxNode}.");

        if (!TryConsumeRateBudget(sessionKey))
            return SeedCalcOutcome.Error(429, "rate_limited", $"Rate limit exceeded (max {MaxCalculationsPerSecond} calculations per second).");

        var items = Program.Items;
        var passives = Program.Passives;
        if (items is null || passives is null)
            return SeedCalcOutcome.Error(503, "unavailable", "Item or passive tree catalogs are not loaded.");

        var entry = TimelessJewelCatalog.ForTreeVersion(version);
        if (entry is null)
            return SeedCalcOutcome.Error(503, "unavailable", "Timeless jewel catalog is not loaded.");

        if (seed < entry.DisplayedMinSeed || seed > entry.DisplayedMaxSeed
            || (entry.DisplayMultiplier > 1 && seed % entry.DisplayMultiplier != 0))
        {
            return SeedCalcOutcome.Error(422, "range", $"Seed must be between {entry.DisplayedMinSeed} and {entry.DisplayedMaxSeed}.");
        }

        GameServer.Core.Protocol.Instance.Item? item;
        try
        {
            item = TimelessJewelCatalog.Create(items, entry.Name, seed, ConquerorIndex);
        }
        catch (Exception ex)
        {
            _log($"[v14-seeds] TimelessJewelCatalog.Create failed: {ex.Message}");
            return SeedCalcOutcome.Error(503, "unavailable", "Timeless jewel data is not ready.");
        }

        if (item is null)
            return SeedCalcOutcome.Error(503, "unavailable", "Could not instantiate timeless jewel specification.");

        var spec = TimelessJewelCatalog.Read(item, items.Mods);
        if (spec is null)
            return SeedCalcOutcome.Error(503, "unavailable", "Could not read timeless jewel specification.");

        var engine = GetOrCreateTimelessEngine();
        if (engine is null || !engine.Loaded)
            return SeedCalcOutcome.Error(503, "unavailable", "Timeless jewel alternate-tree tables are unavailable.");

        var passive = passives.Find(nodeId);
        if (passive is null)
            return SeedCalcOutcome.Error(404, "missing", $"Passive node {nodeId} was not found.");

        var alt = engine.Alternate(passive, spec, passive.GraphId);
        bool pathDependent = version == 11;
        string jewelName = LocalizedJewelName(version, entry.Name, ru);

        if (alt is null)
        {
            string note = ru
                ? (pathDependent
                    ? "Узел не преобразуется этим самоцветом. Версия 11 также зависит от проложенного пути от гнезда до старта класса."
                    : "Узел не преобразуется этим самоцветом (например, гнездо самоцвета, мастерство, стартовый узел или неподходящее восхождение).")
                : (pathDependent
                    ? "This node is not altered by this jewel. Version 11 also depends on the allocated path from the jewel socket to the character class start."
                    : "This node is not altered by this jewel (for example, a jewel socket, mastery, start node, or ineligible ascendancy node).");

            return new SeedCalcOutcome(
                Status: 200,
                ErrorCode: null,
                ErrorMessage: null,
                Version: version,
                JewelName: jewelName,
                Seed: seed,
                Node: passive.GraphId,
                NodeName: passive.Name,
                PathDependent: pathDependent,
                Note: note,
                Rows: []);
        }

        var formatter = _formatter;
        if (formatter is null)
        {
            try { formatter = StatDescriptionFormatter.Load(); }
            catch { formatter = null; }
        }

        var statsOut = new SeedStatDto[alt.Stats.Count];
        for (int i = 0; i < alt.Stats.Count; i++)
        {
            var (statKey, statVal) = alt.Stats[i];
            string label = FormatStatLabel(formatter, statKey, statVal, ru);
            statsOut[i] = new SeedStatDto(label, statVal);
        }

        string rowName = !string.IsNullOrWhiteSpace(alt.Name)
            ? alt.Name.Trim()
            : !string.IsNullOrWhiteSpace(passive.Name)
                ? passive.Name.Trim()
                : (ru ? $"Узел #{passive.GraphId}" : $"Node #{passive.GraphId}");

        string? v11Note = pathDependent
            ? (ru
                ? "Зависит от проложенного пути от гнезда самоцвета до старта класса; результат действует, только если узел попадает на этот путь."
                : "Depends on the allocated path from the jewel socket to the character class start; the effect applies only if this node lies on that path.")
            : null;

        var rowDto = new SeedRowDto(
            Name: rowName,
            Node: passive.GraphId,
            Replaces: alt.Replaces,
            Stats: statsOut,
            Conditional: true);

        return new SeedCalcOutcome(
            Status: 200,
            ErrorCode: null,
            ErrorMessage: null,
            Version: version,
            JewelName: jewelName,
            Seed: seed,
            Node: passive.GraphId,
            NodeName: passive.Name,
            PathDependent: pathDependent,
            Note: v11Note,
            Rows: [rowDto]);
    }

    internal bool TryConsumeRateBudget(string sessionKey)
    {
        string key = string.IsNullOrWhiteSpace(sessionKey) ? "anonymous" : sessionKey;
        long now = ClockTimestampProvider?.Invoke() ?? Stopwatch.GetTimestamp();
        long windowTicks = ClockFrequency; // 1.0 second window

        lock (_rateLock)
        {
            if (IsDisposed) return false;

            if (_sessionWindows.Count >= MaxTrackedSessions && !_sessionWindows.ContainsKey(key))
            {
                var stale = new List<string>();
                foreach (var (k, q) in _sessionWindows)
                {
                    while (q.Count > 0 && now - q.Peek() >= windowTicks)
                        q.Dequeue();
                    if (q.Count == 0) stale.Add(k);
                }
                foreach (string k in stale)
                    _sessionWindows.Remove(k);
                if (_sessionWindows.Count >= MaxTrackedSessions)
                    _sessionWindows.Clear();
            }

            if (!_sessionWindows.TryGetValue(key, out var queue))
            {
                queue = new Queue<long>(MaxCalculationsPerSecond + 1);
                _sessionWindows[key] = queue;
            }

            while (queue.Count > 0 && now - queue.Peek() >= windowTicks)
                queue.Dequeue();

            if (queue.Count >= MaxCalculationsPerSecond)
                return false;

            queue.Enqueue(now);
            return true;
        }
    }

    internal void ResetRateLimits()
    {
        lock (_rateLock)
            _sessionWindows.Clear();
    }

    TimelessJewelEngine? GetOrCreateTimelessEngine()
    {
        var stamp = new EngineStamp(GameData.Current.Revision, GameDataCatalog.Revision);
        var cur = Volatile.Read(ref _cachedEngine);
        if (cur is not null && cur.Stamp.Equals(stamp))
            return cur.Engine;

        lock (_engineLock)
        {
            if (IsDisposed) return null;
            cur = _cachedEngine;
            if (cur is not null && cur.Stamp.Equals(stamp))
                return cur.Engine;

            try
            {
                var created = new TimelessJewelEngine("data");
                EngineBuildCount++;
                Volatile.Write(ref _cachedEngine, new CachedTimelessEngine(stamp, created));
                return created;
            }
            catch (Exception ex)
            {
                _log($"[v14-seeds] TimelessJewelEngine init failed: {ex.Message}");
                return null;
            }
        }
    }

    static string FormatStatLabel(StatDescriptionFormatter? formatter, uint statKey, int value, bool ru)
    {
        string? statName = null;
        try { statName = Program.Stats?.Name(statKey); }
        catch { statName = null; }

        if (!string.IsNullOrWhiteSpace(statName))
        {
            if (formatter is not null)
            {
                string? rendered = formatter.FormatSingleStat(statName, value);
                if (!string.IsNullOrWhiteSpace(rendered))
                    return rendered.Trim();
            }

            string? textLabel = StatTextCatalog.Label(statName, ru);
            if (!string.IsNullOrWhiteSpace(textLabel)
                && !string.Equals(textLabel, statName, StringComparison.Ordinal)
                && (ru || !V14JsonStrict.HasCyrillic(textLabel)))
            {
                return $"{textLabel}: {FormatSigned(value)}";
            }

            string humanized = HumanizeStatName(statName);
            if (humanized.Length > 0)
                return $"{humanized}: {FormatSigned(value)}";
        }

        return ru
            ? $"Характеристика узла: {FormatSigned(value)}"
            : $"Passive stat: {FormatSigned(value)}";
    }

    static string FormatSigned(int value) =>
        value > 0
            ? "+" + value.ToString(CultureInfo.InvariantCulture)
            : value.ToString(CultureInfo.InvariantCulture);

    static string HumanizeStatName(string statName)
    {
        string cleaned = statName.Replace('_', ' ').Trim();
        if (cleaned.Length == 0) return "";
        if (char.IsAsciiLetterLower(cleaned[0]))
            return char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
        return cleaned;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        lock (_engineLock)
            Volatile.Write(ref _cachedEngine, null);

        lock (_rateLock)
            _sessionWindows.Clear();

        v14ToDetach?.DetachSeeds(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed record EngineStamp(int GameDataRevision, long CatalogRevision);
    sealed record CachedTimelessEngine(EngineStamp Stamp, TimelessJewelEngine Engine);
}
