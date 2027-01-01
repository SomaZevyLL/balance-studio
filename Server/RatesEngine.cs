using GameServer.Core.Trade;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

internal sealed class RatesEngine : IDisposable
{
    internal sealed record Edit(string BaseId, double Chaos, double Volume);
    internal sealed record Change(string League, string Name, double? Before, double? After, double? OldVolume, double? Volume);
    internal sealed record PreviewResult(bool Ok, string Token, List<Change> Diff, bool Stale, long SourceHour);
    sealed record Pending(string Token, string Stamp, string Json, DateTimeOffset Until);
    static readonly object Gate = new();
    static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    readonly Dictionary<string, Pending> pending = [];
    readonly string path, history;
    readonly Func<bool> external;
    readonly Action<string> publish;
    readonly Func<Dictionary<string,string>> catalog;
    volatile bool stopped;

    internal static string? Publisher(Func<string, bool> loaded) =>
        loaded("le-trade-plus") ? "le-trade-plus" : loaded("le-trade-bridge") ? "le-trade-bridge"
        : loaded("liveeconomy") ? "liveeconomy" : null;

    static string? LivePublisher() => Publisher(id => Program.ServerMods.IsLoaded(id));
    readonly Func<string?>? publisherName;

    internal static bool IsStale(ExchangeRates doc, long now, double days) =>
        doc.Current != "Baseline" && now - doc.SourceHour > days * 86400d;

    internal sealed record Binding(string League, string Table, bool? Available);
    internal sealed record Availability(string Status, long? SourceHour, string? Current, string? StandardTable,
        string? LeagueTable, double MaxAgeDays, double GoldFee, Binding[] Bindings, string[] UnusedTables);
    readonly object _documentLock = new();
    ExchangeRates? _document;
    DateTime _written;

    // Match CurrencyExchangeModule.MarketOf, including an absent file (built-in Baseline).
    internal static string TableFor(string league, string current, ExchangeOptions options) =>
        (league == ExchangeRates.Standard ? options.StandardPrices : options.LeaguePrices) == ExchangeRatesLeague.Standard
            ? ExchangeRates.Standard : current;

    internal static Availability Describe(ExchangeRates? doc, ExchangeOptions options, long now, IEnumerable<string> leagues)
    {
        string current = doc?.Current ?? "Baseline";
        bool stale = doc is not null && IsStale(doc, now, options.MaxRateAgeDays);
        string status = stale ? "stale" : current == "Baseline" ? "baseline" : "fresh";
        var rows = leagues.Select(league =>
        {
            string table = TableFor(league, current, options);
            return new Binding(league, table, !stale && (doc == null || doc.Leagues.GetValueOrDefault(table) != null));
        }).ToArray();
        return new(status, doc?.SourceHour, current, TableFor(ExchangeRates.Standard, current, options),
            TableFor("", current, options), options.MaxRateAgeDays, options.GoldFee, rows,
            doc == null ? [] : doc.Leagues.Keys.Except(rows.Select(x => x.Table), StringComparer.Ordinal).ToArray());
    }

    internal static Availability Unknown(ExchangeOptions options) =>
        new("unknown", null, null, null, null, options.MaxRateAgeDays, options.GoldFee, [], []);

    bool TryDocument(out ExchangeRates? doc)
    {
        doc = null;
        if (stopped) return false;
        lock (_documentLock)
        {
            try
            {
                var written = File.GetLastWriteTimeUtc(path);
                if (_document != null && written == _written) { doc = _document; return true; }
                string? json = Current();
                if (json is null) { _document = null; return true; }
                if (ExchangeRates.Parse(json) is not { Leagues: not null, Current: not null } parsed) return false;
                _written = written;
                _document = doc = parsed;
                return true;
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or StudioOperationError)
            {
                // The core may keep an earlier snapshot on read errors. Do not claim availability.
                return false;
            }
        }
    }

    internal Availability Market(ExchangeOptions options) => TryDocument(out var doc)
        ? Describe(doc, options, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ProcessSettingsScope.Names()) : Unknown(options);

    // A read uses one publication throughout. Never substitute a built-in or old rate for a live quote.
    internal sealed class QuoteBook(string status, string? table, long? sourceHour, Dictionary<string,ExchangePrice>? prices)
    {
        internal string Status => status;
        internal string? Table => table;
        internal long? SourceHour => sourceHour;

        internal ExchangePrice? Find(string? baseId)
        {
            if (status != "fresh" || baseId is null || prices?.GetValueOrDefault(baseId) is not { } p ||
                !Price(p.Chaos) || p.Volume is not (>= 0 and <= 1e12) ||
                (baseId == ExchangeRates.Chaos && p.Chaos != 1)) return null;
            return p;
        }
    }

    internal static QuoteBook Quotes(ExchangeRates? doc, string league, ExchangeOptions options, long now)
    {
        if (doc is null) return new("missing", null, null, null);
        if (doc.Current == "Baseline") return new("baseline", null, null, null);
        if (doc.SourceHour <= 0 || doc.SourceHour > now || doc.SourceHour % 3600 != 0 ||
            string.IsNullOrWhiteSpace(doc.Current) || !double.IsFinite(options.MaxRateAgeDays) || options.MaxRateAgeDays < 0)
            return new("unknown", null, null, null);
        string table = TableFor(league, doc.Current, options);
        var prices = doc.Leagues.GetValueOrDefault(table);
        string status = prices == null ? "missing" : IsStale(doc, now, options.MaxRateAgeDays) ? "stale" : "fresh";
        return new(status, table, doc.SourceHour, prices);
    }

    internal QuoteBook Quotes(string league) => TryDocument(out var doc)
        ? Quotes(doc, league, ExchangeRateStore.Options, DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        : new("unknown", null, null, null);

    internal bool? HasMarket(string league)
    {
        if (!TryDocument(out var doc)) return null;
        if (doc is null) return true;
        var options = ExchangeRateStore.Options;
        return !IsStale(doc, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), options.MaxRateAgeDays)
            && doc.Leagues.GetValueOrDefault(TableFor(league, doc.Current, options)) != null;
    }

    internal RatesEngine() : this(ExchangeRateStore.File, "data/mods/balance-studio-rate-history",
        () => LivePublisher() != null,
        ExchangeRateStore.Publish, () => Program.Items.All
            .Where(t => t.Supported && t.Class is "StackableCurrency" or "MapFragment" && !ItemDrops.IsRetired(t.Id))
            .DistinctBy(t => t.Id).ToDictionary(t => t.Id, t => t.Name)) { publisherName = LivePublisher; }

    internal RatesEngine(string file, string directory, Func<bool> busy, Action<string> write, Func<Dictionary<string,string>> currencies)
    {
        path = file; history = directory; external = busy; publish = write; catalog = currencies;
    }

    static long Hour => ExchangeRates.QuantizeHour(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    static string Stamp(string? json) => json is null ? "absent" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    static void Require(bool condition) { if (!condition) throw new StudioOperationError(422); }
    static bool Price(double value) => double.IsFinite(value) && value is >= 1e-6 and <= 1e8;
    static bool EditPrice(double value) => double.IsFinite(value) && value is >= 0.0001 and <= 1e8;
    static void Fields(JsonElement e, params string[] keys) =>
        Require(e.ValueKind == JsonValueKind.Object && e.EnumerateObject().All(p => keys.Contains(p.Name)));

    internal static ExchangeRates Parse(string json)
    {
        if (!V14JsonStrict.TryParseStrictObject(Encoding.UTF8.GetBytes(json), out var root, out _))
            throw new StudioOperationError(422);
        Fields(root, "sourceHour", "current", "leagues", "hours");
        Require(root.TryGetProperty("sourceHour", out _) && root.TryGetProperty("leagues", out _));
        ExchangeRates doc;
        try { doc = ExchangeRates.Parse(json) ?? throw new StudioOperationError(422); }
        catch (JsonException) { throw new StudioOperationError(422); }
        Require(doc.SourceHour >= 0 && doc.SourceHour <= Hour && doc.SourceHour % 3600 == 0 &&
            doc.Hours is >= 1 and <= 168 && !string.IsNullOrWhiteSpace(doc.Current) &&
            doc.Leagues is { Count: >= 1 and <= 32 } && doc.Leagues.ContainsKey(ExchangeRates.Standard) &&
            doc.Leagues.ContainsKey(doc.Current));
        foreach (var (league, table) in doc.Leagues)
        {
            Require(!string.IsNullOrWhiteSpace(league) && league.Length <= 80);
            Require(table is { Count: >= 0 and <= 4096 });
            if (league == ExchangeRates.Standard)
                Require(table.Count >= 1 && table.GetValueOrDefault(ExchangeRates.Chaos)?.Chaos == 1);
            else if (table.TryGetValue(ExchangeRates.Chaos, out var chaosPrice))
                Require(chaosPrice?.Chaos == 1);
            var prices = root.GetProperty("leagues").GetProperty(league);
            foreach (var (id, p) in table)
            {
                var row = prices.GetProperty(id);
                Fields(row, "chaos", "volume", "history");
                Require(!string.IsNullOrWhiteSpace(id) && row.TryGetProperty("volume", out _) && p != null &&
                    Price(p.Chaos) && double.IsFinite(p.Volume) && p.Volume is >= 0 and <= 1e12 && p.History is not { Length: > 168 });
                if (p?.History != null)
                    foreach (var h in p.History)
                        Require(h is { Length: 2 } && double.IsFinite(h[0]) && double.IsFinite(h[1]) &&
                            h[0] >= 0 && h[0] <= doc.SourceHour / 3600 &&
                            h[0] == Math.Truncate(h[0]) && (h[1] == 0 || Price(h[1])));
            }
        }
        return doc;
    }

    static ExchangeRates Initial() => new(Hour, ExchangeRates.Standard,
        new() { [ExchangeRates.Standard] = new() { [ExchangeRates.Chaos] = new(1,0) } });

    string? Current()
    {
        if (stopped) throw new StudioOperationError(503);
        try { return File.ReadAllText(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    string Journal => Path.Combine(history,"publications.log");

    // A file name alone is not proof of a successful publication.
    Dictionary<string,string> Versions()
    {
        var versions = new Dictionary<string,string>(StringComparer.Ordinal);
        if (!File.Exists(Journal)) return versions;
        foreach (string line in File.ReadLines(Journal).Reverse())
        {
            var fields = line.Split(' ');
            if (fields.Length != 4 || !Guid.TryParseExact(fields[1],"N",out _)) continue;
            var file = Path.Combine(history,fields[1]+".json");
            if (File.Exists(file) && !File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))
                versions.TryAdd(fields[1],fields[2]);
        }
        return versions;
    }

    internal object Read(string? league, string q, int page, string? gameLeague = null)
    {
        lock (Gate)
        {
            string? json = Current();
            var doc = json == null ? Initial() : Parse(json);
            var options = ExchangeRateStore.Options;
            league ??= TableFor(gameLeague ?? ExchangeRates.Standard, doc.Current, options);
            if (!doc.Leagues.TryGetValue(league, out var table)) throw new StudioOperationError(422);
            var names = catalog();
            var all = names.Where(x => x.Value.Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => table.ContainsKey(x.Key)).ThenBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new { baseId = x.Key, name = x.Value, chaos = table.GetValueOrDefault(x.Key)?.Chaos,
                    volume = table.GetValueOrDefault(x.Key)?.Volume }).ToArray();
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            double maxAgeDays = options.MaxRateAgeDays;
            var market = Describe(json == null ? null : doc, options, now, ProcessSettingsScope.Names());
            string stamp = Stamp(json);
            string? blocker = publisherName?.Invoke() ?? (external() ? "external" : File.Exists(path + ".new") ? "writing" : null);
            string source = json == null || doc.Current == "Baseline" ? "baseline"
                : File.Exists(Journal) && File.ReadLines(Journal).LastOrDefault()?.EndsWith(" " + stamp, StringComparison.Ordinal) == true
                    ? "balance-studio" : "file";
            string status = source == "baseline" ? "baseline" : IsStale(doc, now, maxAgeDays) ? "stale" : "fresh";
            return new { ok = true, stamp, market, exists = json != null, doc.SourceHour, league, source, status, blocker,
                currentLeague = doc.Current, ageSeconds = json is null ? (long?)null : Math.Max(0, now - doc.SourceHour), maxAgeDays,
                leagues = doc.Leagues.Keys, restoreIds = Versions().Keys.ToArray(), blocked = blocker != null,
                page, total = all.Length, rows = all.Skip((page-1)*12).Take(12)
                    .Select(r => new { r.baseId, r.name, r.chaos, r.volume, iconArt = IconCatalog.ByBaseId(r.baseId) }) };
        }
    }

    string? Check(string stamp)
    {
        string? json = Current();
        if (stamp != Stamp(json) || external() || File.Exists(path + ".new")) throw new StudioOperationError(409);
        return json;
    }

    internal PreviewResult Preview(string session, string stamp, string? league, Edit[]? edits, string? restore)
    {
        lock (Gate)
        {
            string? original = Check(stamp);
            var names = catalog();
            var before = original == null ? Initial() : Parse(original);
            ExchangeRates next;
            if (restore != null)
            {
                if (original == null || !Versions().TryGetValue(restore, out var expected)) throw new StudioOperationError(404);
                var saved = File.ReadAllText(Path.Combine(history, restore + ".json"));
                if (Stamp(saved) != expected) throw new StudioOperationError(409);
                next = Parse(saved);
            }
            else
            {
                next = original == null ? Initial() : Parse(original);
                if (league == null || !next.Leagues.TryGetValue(league, out var table) || edits is not { Length: >= 1 and <= 32 })
                    throw new StudioOperationError(422);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var edit in edits)
                {
                    Require(names.ContainsKey(edit.BaseId) && seen.Add(edit.BaseId) && EditPrice(edit.Chaos) &&
                        double.IsFinite(edit.Volume) && edit.Volume is >= 0 and <= 1e12 &&
                        (edit.BaseId != ExchangeRates.Chaos || edit.Chaos == 1));
                    table[edit.BaseId] = new(edit.Chaos, edit.Volume, table.GetValueOrDefault(edit.BaseId)?.History);
                }
            }
            string json = JsonSerializer.Serialize(next, Web);
            next = Parse(json);
            List<Change> diff = [];
            foreach (string l in before.Leagues.Keys.Union(next.Leagues.Keys))
            {
                var a = before.Leagues.GetValueOrDefault(l) ?? new();
                var b = next.Leagues.GetValueOrDefault(l) ?? new();
                foreach (string id in a.Keys.Union(b.Keys))
                {
                    var old = original == null ? null : a.GetValueOrDefault(id);
                    var value = b.GetValueOrDefault(id);
                    if (JsonSerializer.Serialize(old) != JsonSerializer.Serialize(value))
                        diff.Add(new(l, names.GetValueOrDefault(id) ?? "—", old?.Chaos, value?.Chaos, old?.Volume, value?.Volume));
                }
            }
            Require(diff.Count != 0 || next.SourceHour != before.SourceHour || next.Hours != before.Hours || next.Current != before.Current);
            var now = DateTimeOffset.UtcNow;
            foreach (var key in pending.Keys.Where(k => pending[k].Until <= now).ToArray()) pending.Remove(key);
            var token = InspectEngine.RandomId();
            pending[session] = new(token, stamp, json, now.AddSeconds(60));
            return new(true, token, diff, IsStale(next, now.ToUnixTimeSeconds(), ExchangeRateStore.Options.MaxRateAgeDays), next.SourceHour);
        }
    }

    internal object Publish(string session, string stamp, string token)
    {
        lock (Gate)
        {
            if (!pending.TryGetValue(session, out var job) || job.Token != token) throw new StudioOperationError(409);
            pending.Remove(session);
            if (job.Stamp != stamp || job.Until <= DateTimeOffset.UtcNow) throw new StudioOperationError(409);
            var doc = Parse(job.Json);
            var original = Check(stamp);
            Directory.CreateDirectory(history);
            string id = original == null ? "-" : Guid.NewGuid().ToString("N");
            if (original != null)
            {
                string file = Path.Combine(history, id + ".json");
                using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                stream.Write(Encoding.UTF8.GetBytes(original));
                stream.Flush(true);
            }
            Check(stamp);
            try
            {
                publish(job.Json);
                if (Current() != job.Json) throw new StudioOperationError(409);
                File.AppendAllText(Journal, $"{DateTimeOffset.UtcNow:O} {id} {stamp} {Stamp(job.Json)}\n");
            }
            catch
            {
                // Never roll back over a concurrent publisher.
                if (File.Exists(path) && File.ReadAllText(path) == job.Json)
                {
                    if (original != null) publish(original);
                    else File.Delete(path);
                }
                throw;
            }
            return new { ok = true, stamp = Stamp(job.Json), doc.SourceHour };
        }
    }

    public void Dispose() { lock (Gate) { stopped = true; pending.Clear(); } }
}
