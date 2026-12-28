using System.Collections.Immutable;
using System.Reflection;
using System.Text.RegularExpressions;

namespace BalanceStudio;

public sealed record VariantChangeDto(string? From, string To);

public sealed record VariantItemDto(string Name, VariantChangeDto[] Changes);

public sealed record VariantsQueryResult(
    bool Available,
    string Kind,
    VariantItemDto[] Rows,
    int Total,
    int TotalRows,
    int CatalogTotalNames,
    int CatalogTotalRows,
    int Page);

/// <summary>
/// V14-30 Unique item variants read-only browser engine (R-profile section <c>"variants"</c>).
/// Reads <c>unique_item_foulborn_mods</c> and <c>unique_item_vestigial_mods</c> from <c>GameData.Store</c>,
/// groups rows ordinally by item name without losing multi-replacement items, caches per <c>GameData.Current.Revision</c>,
/// resolves human-readable modifier descriptions (never exposing technical mod IDs as display labels),
/// and releases cached memory on <see cref="Dispose"/>.
/// </summary>
public sealed class VariantsEngine : IDisposable
{
    public const string SectionSlug = "variants";
    public const string KindFoulborn = "foulborn";
    public const string KindVestigial = "vestigial";
    public const string UnavailableRu = "Описание недоступно";
    public const string UnavailableEn = "Description unavailable";

    static readonly Regex TechnicalModIdRx = new(@"^[A-Z][A-Za-z0-9_]+$", RegexOptions.Compiled);

    readonly StatDescriptionFormatter? _formatter;
    readonly Action<string> _log;
    readonly object _gate = new();
    readonly object _cacheLock = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    CachedVariants? _cache;
    int _disposed;

    public VariantsEngine(StatDescriptionFormatter? formatter, Action<string> log)
    {
        _formatter = formatter;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    internal int CacheBuildCount { get; private set; }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(VariantsEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachVariants(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = SectionSlug,
        ParentTab = "uniques",
        TargetKey = "v1430",
        TitleRu = "Варианты уникальных предметов",
        TitleEn = "Unique variants",
        Kind = V14SheetKind.R,
        IsPrivate = false,
        PublishRules = false,
        HandleReadAsync = (ctx, _) => Task.FromResult(WebEditorServer.HandleV14VariantsRead(ctx, this, isPortal: false)),
    };

    public VariantsQueryResult Query(string kind, string query, int page, int pageSize, bool ru, bool isPortal)
    {
        _ = isPortal; // Both admin and portal return strictly human-readable labels with zero raw technical mod IDs.
        if (IsDisposed)
            return new(false, kind, [], 0, 0, 0, 0, 1);

        var snapshot = GetOrBuildCache();
        if (snapshot is null)
            return new(false, kind, [], 0, 0, 0, 0, 1);

        var bucket = string.Equals(kind, KindVestigial, StringComparison.Ordinal)
            ? snapshot.Vestigial
            : snapshot.Foulborn;

        string q = (query ?? "").Trim();
        string fallback = ru ? UnavailableRu : UnavailableEn;

        var matched = new List<VariantItemDto>(bucket.Items.Length);
        int matchedRows = 0;

        foreach (var item in bucket.Items)
        {
            bool nameHit = q.Length == 0 || item.Name.Contains(q, StringComparison.OrdinalIgnoreCase);
            bool modHit = false;

            if (!nameHit)
            {
                for (int i = 0; i < item.Changes.Length; i++)
                {
                    var ch = item.Changes[i];
                    string? fromTxt = ch.HasFrom ? (ch.FromLabel ?? fallback) : null;
                    string toTxt = ch.ToLabel ?? fallback;
                    if ((fromTxt is not null && fromTxt.Contains(q, StringComparison.OrdinalIgnoreCase))
                        || toTxt.Contains(q, StringComparison.OrdinalIgnoreCase))
                    {
                        modHit = true;
                        break;
                    }
                }
            }

            if (!nameHit && !modHit) continue;

            var changesDto = new VariantChangeDto[item.Changes.Length];
            for (int i = 0; i < item.Changes.Length; i++)
            {
                var ch = item.Changes[i];
                string? fromTxt = ch.HasFrom ? (ch.FromLabel ?? fallback) : null;
                string toTxt = ch.ToLabel ?? fallback;
                changesDto[i] = new VariantChangeDto(fromTxt, toTxt);
            }
            matched.Add(new VariantItemDto(item.Name, changesDto));
            matchedRows += changesDto.Length;
        }

        int total = matched.Count;
        int effPageSize = Math.Max(1, pageSize);
        int totalPages = Math.Max(1, (total + effPageSize - 1) / effPageSize);
        int clampedPage = Math.Clamp(page, 1, totalPages);
        int skip = (clampedPage - 1) * effPageSize;
        var pageRows = matched.Skip(skip).Take(effPageSize).ToArray();

        return new VariantsQueryResult(
            Available: true,
            Kind: string.Equals(kind, KindVestigial, StringComparison.Ordinal) ? KindVestigial : KindFoulborn,
            Rows: pageRows,
            Total: total,
            TotalRows: matchedRows,
            CatalogTotalNames: bucket.Items.Length,
            CatalogTotalRows: bucket.TotalRowCount,
            Page: clampedPage);
    }

    CachedVariants? GetOrBuildCache()
    {
        // Script host exposes GameData, but does not reference GameServer.Storage at compile time.
        object? store = typeof(GameData).GetProperty("Store", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        if (store is null) return null;

        int rev = GameData.Current.Revision;
        long itemsRev = Program.Items?.Revision ?? -1;
        var stamp = new CacheStamp(rev, store, itemsRev);

        var cur = Volatile.Read(ref _cache);
        if (cur is not null && cur.Stamp.Equals(stamp))
            return cur;

        lock (_cacheLock)
        {
            if (IsDisposed) return null;
            cur = _cache;
            if (cur is not null && cur.Stamp.Equals(stamp))
                return cur;

            try
            {
                var built = BuildCache(stamp, store);
                if (built is null) return null;
                CacheBuildCount++;
                Volatile.Write(ref _cache, built);
                return built;
            }
            catch (Exception ex)
            {
                _log($"[v14-variants] failed to load unique variant tables: {ex.Message}");
                return null;
            }
        }
    }

    CachedVariants? BuildCache(CacheStamp stamp, object store)
    {
        var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
        if (loadRows is null)
            return null;

        var mods = Program.Items?.Mods;
        var formatter = _formatter;
        if (formatter is null)
        {
            try { formatter = StatDescriptionFormatter.Load(); }
            catch { formatter = null; }
        }
        var formattedModCache = new Dictionary<string, string?>(StringComparer.Ordinal);

        string? ResolveModLabel(string? modId)
        {
            if (string.IsNullOrWhiteSpace(modId)) return null;
            string cleanId = modId.Trim();
            if (formattedModCache.TryGetValue(cleanId, out string? cached))
                return cached;
            string? resolved = FormatModLabel(mods, formatter, cleanId);
            formattedModCache[cleanId] = resolved;
            return resolved;
        }

        // 1. unique_item_foulborn_mods: order "name, original_mod", preserve all multi-row replacements per name.
        if (loadRows.Invoke(store, ["unique_item_foulborn_mods", "name, original_mod"])
            is not IEnumerable<IReadOnlyDictionary<string, object?>> foulbornRaw)
            return null;
        var foulbornBucket = BuildBucket(
            foulbornRaw,
            hasFrom: true,
            fromCol: "original_mod",
            toCol: "foulborn_mod",
            ResolveModLabel);

        // 2. unique_item_vestigial_mods: order "name, mod", from = null, to = mod.
        if (loadRows.Invoke(store, ["unique_item_vestigial_mods", "name, mod"])
            is not IEnumerable<IReadOnlyDictionary<string, object?>> vestigialRaw)
            return null;
        var vestigialBucket = BuildBucket(
            vestigialRaw,
            hasFrom: false,
            fromCol: null,
            toCol: "mod",
            ResolveModLabel);

        return new CachedVariants(stamp, foulbornBucket, vestigialBucket);
    }

    static CachedBucket BuildBucket(
        IEnumerable<IReadOnlyDictionary<string, object?>> rawRows,
        bool hasFrom,
        string? fromCol,
        string toCol,
        Func<string?, string?> resolveLabel)
    {
        var grouped = new Dictionary<string, List<CachedChange>>(StringComparer.Ordinal);
        int totalRowCount = 0;

        foreach (var row in rawRows)
        {
            string name = ReadText(row, "name");
            if (name.Length == 0) continue;

            string? fromId = hasFrom && fromCol is not null ? ReadText(row, fromCol) : null;
            string toId = ReadText(row, toCol);

            string? fromLabel = hasFrom ? resolveLabel(fromId) : null;
            string? toLabel = resolveLabel(toId);

            if (!grouped.TryGetValue(name, out var list))
            {
                list = [];
                grouped[name] = list;
            }
            list.Add(new CachedChange(hasFrom, fromLabel, toLabel));
            totalRowCount++;
        }

        var items = grouped
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new CachedItem(kv.Key, [.. kv.Value]))
            .ToImmutableArray();

        return new CachedBucket(items, totalRowCount);
    }

    static string ReadText(IReadOnlyDictionary<string, object?> row, string column) =>
        row.TryGetValue(column, out object? val) && val is string s ? s.Trim() : "";

    internal static string? FormatModLabel(ModCatalog? mods, StatDescriptionFormatter? formatter, string modId)
    {
        if (string.IsNullOrWhiteSpace(modId) || mods is null)
            return null;

        var mod = mods.ById(modId);
        if (mod is null)
            return null;

        if (mod.Stats.Count == 0)
        {
            if (!string.IsNullOrWhiteSpace(mod.Name) && !LooksLikeTechnicalId(mod.Name, mod.Id))
                return mod.Name.Trim();
            return null;
        }

        if (formatter is not null)
        {
            string formatted = formatter.FormatMod(mod).Trim();
            if (formatted.Length > 0
                && !LooksLikeTechnicalId(formatted, mod.Id)
                && !formatted.Contains("stat_", StringComparison.OrdinalIgnoreCase))
            {
                return formatted;
            }
        }

        if (!string.IsNullOrWhiteSpace(mod.Name) && !LooksLikeTechnicalId(mod.Name, mod.Id))
            return mod.Name.Trim();

        return null;
    }

    static bool LooksLikeTechnicalId(string text, string modId)
    {
        string trimmed = text.Trim();
        if (trimmed.Length == 0) return true;
        if (string.Equals(trimmed, modId, StringComparison.OrdinalIgnoreCase)) return true;
        if (!trimmed.Contains(' ', StringComparison.Ordinal) && TechnicalModIdRx.IsMatch(trimmed))
            return true;
        return false;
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

        lock (_cacheLock)
            Volatile.Write(ref _cache, null);

        v14ToDetach?.DetachVariants(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed record CacheStamp(int GameDataRevision, object Store, long ItemsRevision);
    sealed record CachedChange(bool HasFrom, string? FromLabel, string? ToLabel);
    sealed record CachedItem(string Name, ImmutableArray<CachedChange> Changes);
    sealed record CachedBucket(ImmutableArray<CachedItem> Items, int TotalRowCount);
    sealed record CachedVariants(CacheStamp Stamp, CachedBucket Foulborn, CachedBucket Vestigial);
}
