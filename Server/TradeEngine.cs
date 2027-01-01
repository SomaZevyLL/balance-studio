using GameServer.Core;
using GameServer.Core.Accounts;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BalanceStudio;

internal sealed class TradeEngine : IDisposable
{
    static readonly Regex Pattern = new(@"^\s*~(?:b/o|price|exact)\s+(\d+)\s+(.+?)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    volatile bool stopped;

    internal static string Alias(string code) => code.ToLowerInvariant() switch
    {
        "c" => "chaos", "div" => "divine", "ex" or "exa" => "exalted", "fuse" => "fusing",
        "jew" or "jeweller" => "jewellers", "chrom" => "chrome", "alc" => "alch",
        "trans" => "transmute", "chanc" => "chance", "wis" => "wisdom", _ => code
    };

    static Dictionary<string, int> Codes()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (!ClientTables.Has("ItemNoteCode") || !ClientTables.Has("CurrencyItems")) return map;
        var currencies = ClientTables.Table("CurrencyItems");
        foreach (var row in ClientTables.Table("ItemNoteCode"))
            if (row.TextOrNull("Code") is { Length: > 0 } code &&
                row.IntOrNull("CurrencyItem") is int i && i >= 0 && i < currencies.Count &&
                currencies[i].IntOrNull("BaseItemTypesKey") is int key && key >= 0)
                map.TryAdd(code.Trim(), key);
        return map;
    }

    static string? Currency(string code, Dictionary<string,int> codes)
    {
        var catalog = Program.Items;
        if (code.Equals("gold", StringComparison.OrdinalIgnoreCase))
            return !ItemDrops.IsRetired(ItemDrops.GoldId) ? catalog.Find(ItemDrops.GoldId)?.Name : null;
        if (codes.TryGetValue(Alias(code), out int row) && catalog.Row(row) is { Supported: true } c &&
            !ItemDrops.IsRetired(c.Id)) return c.Name;
        if (catalog.Find(code) is { Supported: true } item && !ItemDrops.IsRetired(item.Id) &&
            item.Name.Equals(code, StringComparison.OrdinalIgnoreCase) &&
            (item.Class is "StackableCurrency" or "MapFragment" || item.Id == ItemDrops.GoldId)) return item.Name;
        return null;
    }

    internal static (uint Amount, string Label, string Origin, string Status) Price(string? note, string tab, Func<string,string?> resolve)
    {
        static string[] Lines(string? text) => text?.Split(['\r','\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        var lines = Lines(note);
        if (lines.Any(s => s.StartsWith("~skip", StringComparison.OrdinalIgnoreCase))) return (0, "", "item", "skipped");
        foreach (var origin in new[] { "item", "tab" })
        {
            foreach (string line in origin == "item" ? lines : Lines(tab))
            {
                if (line.StartsWith("~skip", StringComparison.OrdinalIgnoreCase)) break;
                var m = Pattern.Match(line);
                if (m.Success && uint.TryParse(m.Groups[1].Value, out uint amount) && amount > 0 &&
                    resolve(m.Groups[2].Value.Trim()) is { } label) return (amount, label, origin, "priced");
            }
        }
        return (0, "", lines.Length > 0 ? "item" : "tab", "invalid");
    }

    internal static bool Allowed(bool? leagueSsf, bool onlineSsf) => leagueSsf == false && !onlineSsf;
    internal static bool Visible(AccountStash.SavedTab tab) => !tab.Hidden && tab.Public && tab.Type == StashRules.Trade;

    internal sealed record Listing(int Tab, string Base, string? BaseId, int Quantity, uint Amount,
        string PriceLabel, string Origin, string Status);

    internal static object Appraise(IEnumerable<Listing> rows, int page, RatesEngine.QuoteBook market,
        Func<string?,string> icon)
    {
        int total = 0, quoted = 0, skipped = 0, invalid = 0, missing = 0;
        long quantity = 0, valued = 0;
        decimal sum = 0;
        var visible = new List<object>(12);
        using var version = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        version.AppendData(JsonSerializer.SerializeToUtf8Bytes(new { market.Table, market.Status, market.SourceHour }));
        foreach (var listing in rows)
        {
            // Suggested market value of the stack is independent of the seller's asking price.
            var row = listing.Status == "priced" && (listing.Quantity <= 0 || listing.Amount == 0)
                ? listing with { Status = "invalid" } : listing;
            var price = row.Status == "priced" ? market.Find(row.BaseId) : null;
            decimal? unit = price is null ? null : (decimal)price.Chaos;
            decimal? stack = unit * row.Quantity;
            string confidence = price is null ? "none" : price.Volume > 0 ? "traded" : "low";
            if (row.Status == "skipped") skipped++;
            else if (row.Status != "priced") invalid++;
            else
            {
                quantity += row.Quantity;
                if (stack is { } amount)
                {
                    quoted++;
                    valued += row.Quantity;
                    sum += amount;
                }
                else missing++;
            }
            // Hash only this permitted result set, independent of the requested page and session.
            version.AppendData(JsonSerializer.SerializeToUtf8Bytes(new { row, unit, confidence }));
            if (total++ >= (page - 1) * 12 && visible.Count < 12)
                visible.Add(new { row.Tab, row.Base, row.Quantity, row.Amount, row.PriceLabel, row.Origin,
                    row.Status, unit, stack, confidence, iconArt = icon(row.BaseId) });
        }
        return new
        {
            ok = true, source = "saved", page, total, rows = visible,
            version = Convert.ToHexString(version.GetHashAndReset()),
            market = new { source = "exchange", currency = "chaos", market.Table, market.SourceHour, market.Status },
            batch = new { quantity, valued, quoted, skipped, invalid, missing, sum = quoted > 0 ? sum : (decimal?)null }
        };
    }

    internal object Read(InspectEngine.Target target, int page, string q, bool en, RatesEngine? rates = null)
    {
        if (stopped) throw new StudioOperationError(503);
        bool? ssf = LeagueCatalog.Startup.FindLoaded(target.League)?.Ssf;
        if (ssf == null && target.League == LeagueCatalog.Standard) ssf = false;
        if (!Allowed(ssf, target.Online()?.Character.Ssf == true))
            throw new StudioOperationError(403);
        string key = "trade:" + target.Key;
        var save = Saves.LoadStash(key);
        IEnumerable<Listing> Listings()
        {
            if (save is null) yield break;
            var codes = Codes();
            // Persisted headers omit Public. Honor only the explicit public set used by AccountStash.
            var published = save.ModuleData?.GetValueOrDefault("stash.public-tabs.v1") is string flags
                ? JsonSerializer.Deserialize<HashSet<int>>(flags) : null;
            var notes = save.ModuleData?.GetValueOrDefault("stash.item-notes.v1") is string json
                ? JsonSerializer.Deserialize<Dictionary<uint,string>>(json) : null;
            for (int i = 0; i < save.Tabs.Count; i++)
            {
                var tab = save.Tabs[i];
                if (!Visible(tab with { Public = tab.Public || published?.Contains(i) == true })) continue;
                foreach (var p in Saves.LoadStashTab(key, i) ?? tab.Items)
                {
                    var item = Program.Items.ByHash(p.Item.Type);
                    if (item != null && ItemDrops.IsRetired(item.Id)) continue;
                    string name = InspectEngine.ItemInfo(p, en).Name;
                    if (!name.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
                    var price = Price(p.Item.Note ?? notes?.GetValueOrDefault(p.Id), tab.Name, code => Currency(code, codes));
                    string? baseId = item is { Supported: true, Class: "StackableCurrency" or "MapFragment" } ? item.Id : null;
                    yield return new(i, name, baseId, p.Item.StackSize, price.Amount, price.Label, price.Origin, price.Status);
                }
            }
        }
        return Appraise(Listings(), page, rates?.Quotes(target.League) ?? new("unknown", null, null, null), IconCatalog.ByBaseId);
    }

    public void Dispose() => stopped = true;
}
