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
    internal string Status => _status;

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
            if (!seen.Add((offer, reward, row.IntOrNull("__col16") ?? 0))) continue;
            if (!gems.TryGetValue(reward, out var gem)) gem = (5, "");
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
                    if (key == "Characters") { copy[key] = Array.Empty<int>(); continue; }
                    try { copy[key] = entry.Row.Get(key); }
                    // This unused list can contain [null] on stock rows, which ClientRow.Get cannot decode.
                    catch (InvalidCastException) when (key == "__col12") { copy[key] = null; }
                }
                rows.Add(copy);
            }
        }
        return ClientTable.FromRows(TableName, rows);
    }

    static void Replace(ClientTable expected, ClientTable next)
    {
        // ApplyOverlay publishes a complete set. The public Tables field on ff78341afe's cache key also
        // includes *server* overlays added after a merged snapshot. Do not load the whole stock database.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var key = ClientTables.CacheKey;
            var identity = ClientTables.OverlayIdentity;
            var active = key.GetType().GetField("Tables")?.GetValue(key) as IReadOnlyDictionary<string, ClientTable>
                ?? MergedContentSnapshot.Current?.Tables;
            var tables = active is null ? new Dictionary<string, ClientTable>(StringComparer.Ordinal)
                : new Dictionary<string, ClientTable>(active, StringComparer.Ordinal);
            tables[TableName] = next;
            if (!ReferenceEquals(ClientTables.TableOrNull(TableName), expected))
                throw new InvalidOperationException("QuestRewards was changed by another owner.");
            if (!ReferenceEquals(ClientTables.CacheKey, key)) continue;
            ClientTables.ApplyOverlay(tables, identity);
            return;
        }
        throw new InvalidOperationException("Client tables changed during the quest reward update.");
    }

    internal void SetEnabled(bool enabled)
    {
        lock (PublishGate)
        {
            if (_disposed) return;
            if (!enabled && _published is null) { _status = "disabled"; return; }
            try
            {
                var current = ClientTables.Table(TableName);
                if (!enabled)
                {
                    if (ReferenceEquals(_published, current))
                        Replace(current, ClientTables.StockTableOrNull(TableName)
                            ?? throw new InvalidOperationException("No stock QuestRewards table."));
                    _published = null;
                    _status = "disabled";
                    return;
                }
                if (ReferenceEquals(current, _published)) return;
                // Never take over another provider's quest rewards on startup or after a reload.
                if (!ReferenceEquals(current, ClientTables.StockTableOrNull(TableName)))
                {
                    _published = null;
                    _status = "conflict";
                    log("[quest-gems] Another provider owns QuestRewards. Leaving its table intact.");
                    return;
                }
                var expanded = Build(current, ClientTables.Table("SkillGems"), ClientTables.Table("BaseItemTypes"));
                Replace(current, expanded);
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
