using GameServer.Core;

namespace BalanceStudio;

/// <summary>One table, one owner. The game's quest catalogue is resolved on each NPC conversation.</summary>
internal sealed class QuestGemsAllClassesEngine(Action<string> log) : IDisposable
{
    const string TableName = "QuestRewards";
    static readonly object PublishGate = new();
    ClientTable? _published;
    bool _disposed;
    volatile string _status = "disabled";
    object? _generation;
    bool _explicitStock, _requested;
    internal bool Requested { get { lock (PublishGate) return _requested; } }
    internal string Status
    {
        get
        {
            lock (PublishGate)
            {
                if (_published is null || !_requested) return _status;
                var generation = ClientTables.CacheKey;
                if (!ReferenceEquals(ClientTables.TableOrNull(TableName), _published)
                    || !ReferenceEquals(ClientTables.CacheKey, generation)) return "overwritten";
                // A later full publication can keep our exact table. Revalidate
                // ownership and observe the new key without publishing anything.
                if (!ReferenceEquals(_generation, generation)) _generation = generation;
                return "active";
            }
        }
    }

    internal static string Describe(string status, bool ru) => status switch
    {
        "active" => ru ? "активно" : "active",
        "conflict" => ru ? "запрошено, конфликт с другой таблицей" : "requested, conflicting table",
        "overwritten" => ru ? "запрошено, публикация заменена" : "requested, publication overwritten",
        "error" => ru ? "ошибка публикации" : "publication failed",
        "disabled" => ru ? "выключено" : "disabled",
        _ => ru ? "запрошено, ожидает применения" : "requested, awaiting application"
    };

    internal static ClientTable Build(ClientTable rewards, ClientTable skills, ClientTable items)
    {
        var gems = new Dictionary<int, (int Colour, string Name)>();
        foreach (var gem in skills)
        {
            int colour = gem.IntOrNull("GemColour") ?? 0;
            if (colour is < 1 or > 4 || gem.IntOrNull("BaseItemTypesKey") is not { } id) continue;
            gems.TryAdd(id, (colour, items.Row(id)?.TextOrNull("Name") ?? ""));
        }

        var seen = new HashSet<(int Offer, int Reward, int Mode)>();
        var choices = new List<(int Offer, int Colour, string Name, ClientRow Row)>();
        foreach (var row in rewards)
        {
            int offer = row.Int("RewardOffer"), reward = row.Int("Reward");
            if (!gems.TryGetValue(reward, out var gem)) gem = (5, "");
            else if (!seen.Add((offer, reward, row.IntOrNull("__col16") ?? 0))) continue;
            choices.Add((offer, gem.Colour, gem.Name, row));
        }
        var columns = rewards.Columns.ToArray();
        var rows = new List<IReadOnlyDictionary<string, object?>>(choices.Count);
        foreach (var offer in choices.GroupBy(x => x.Offer))
        {
            // LINQ's stable order also keeps flasks, books and equipment in their original relative order.
            foreach (var entry in offer.OrderBy(x => x.Colour).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                var copy = new Dictionary<string, object?>(columns.Length, StringComparer.Ordinal);
                foreach (string key in columns)
                {
                    if (key == "Characters") { copy[key] = entry.Colour <= 4 ? Array.Empty<int>() : entry.Row.Ints(key).ToArray(); continue; }
                    try { copy[key] = entry.Row.Get(key); }
                    // This unused list can contain [null] on stock rows, which ClientRow.Get cannot decode.
                    catch (InvalidCastException) when (key == "__col12") { copy[key] = null; }
                }
                rows.Add(copy);
            }
        }
        return ClientTable.FromRows(TableName, rows);
    }

    // v0.11.0 replaces the whole snapshot and has no compare-and-swap API.
    // Never guess the table set from a previous merged-content publication.
    void Replace(ClientTable expected, ClientTable? next, object key)
    {
        var identity = ClientTables.OverlayIdentity;
        var type = key.GetType();
        if (type.DeclaringType != typeof(ClientTables) || type.Name is not ("Store" or "Overlay"))
            throw new InvalidOperationException("Unrecognized ClientTables generation.");
        var tables = new Dictionary<string, ClientTable>(StringComparer.Ordinal);
        if (type.Name == "Overlay")
        {
            var current = type.GetField("Tables")?.GetValue(key) as IReadOnlyDictionary<string, ClientTable>
                ?? throw new InvalidOperationException("Unknown ClientTables overlay shape.");
            foreach (var pair in current) tables.Add(pair.Key, pair.Value);
        }
        if (next is not null)
        {
            _explicitStock = tables.ContainsKey(TableName);
            tables[TableName] = next;
        }
        else if (_explicitStock)
            tables[TableName] = ClientTables.StockTableOrNull(TableName) ?? throw new InvalidOperationException("No stock QuestRewards.");
        else tables.Remove(TableName);

        if (!ReferenceEquals(ClientTables.TableOrNull(TableName), expected) || !ReferenceEquals(key, ClientTables.CacheKey))
            throw new InvalidOperationException("Client tables changed during the quest reward update.");
        if (tables.Count == 0 && identity is null) ClientTables.ClearOverlay();
        else ClientTables.ApplyOverlay(tables, identity);
        _generation = next is null ? null : ClientTables.CacheKey;
    }

    internal void SetEnabled(bool enabled)
    {
        lock (PublishGate)
        {
            if (_disposed) return;
            _requested = enabled;
            if (!enabled && _published is null) { _status = "disabled"; return; }
            _status = enabled ? "requested" : "disabled";
            try
            {
                var key = ClientTables.CacheKey;
                var current = ClientTables.Table(TableName);
                if (!enabled)
                {
                    if (ReferenceEquals(_published, current)) Replace(current, null, key);
                    _published = null;
                    _generation = null;
                    return;
                }
                if (ReferenceEquals(current, _published)) { _generation = key; _status = "active"; return; }
                _published = null;
                _generation = null;
                if (!ReferenceEquals(current, ClientTables.StockTableOrNull(TableName)))
                {
                    _status = "conflict";
                    log("[quest-gems] Another provider owns QuestRewards. Leaving its table intact.");
                    return;
                }
                var expanded = Build(current, ClientTables.Table("SkillGems"), ClientTables.Table("BaseItemTypes"));
                Replace(current, expanded, key);
                _published = expanded;
                _status = "active";
            }
            catch (Exception ex)
            {
                _status = "error";
                log($"[quest-gems] Could not update QuestRewards: {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        lock (PublishGate)
        {
            if (_disposed) return;
            SetEnabled(false);
            _disposed = true;
        }
    }
}
