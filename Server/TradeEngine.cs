using GameServer.Core;
using GameServer.Core.Accounts;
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
    internal object Read(InspectEngine.Target target, int page, string q, bool en)
    {
        if (stopped) throw new StudioOperationError(503);
        bool? ssf = LeagueCatalog.Startup.FindLoaded(target.League)?.Ssf;
        if (ssf == null && target.League == LeagueCatalog.Standard) ssf = false;
        if (!Allowed(ssf, target.Online()?.Character.Ssf == true))
            throw new StudioOperationError(403);
        string key = "trade:" + target.Key;
        var save = Saves.LoadStash(key);
        var rows = new List<object>();
        if (save is not null)
        {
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
                    if (Program.Items.ByHash(p.Item.Type) is { } item && ItemDrops.IsRetired(item.Id)) continue;
                    string name = InspectEngine.ItemInfo(p, en).Name;
                    if (!name.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
                    var price = Price(p.Item.Note ?? notes?.GetValueOrDefault(p.Id), tab.Name, code => Currency(code, codes));
                    rows.Add(new { tab = i, @base = name, price.Amount, priceLabel = price.Label, price.Origin, price.Status });
                }
            }
        }
        return new { ok = true, source = "saved", page, total = rows.Count, rows = rows.Skip((page-1)*12).Take(12) };
    }

    public void Dispose() => stopped = true;
}
