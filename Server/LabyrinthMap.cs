using System.Net;
using System.Text.Json.Nodes;

namespace BalanceStudio;

internal static class LabyrinthMap
{
    internal sealed record Secret(string Id, int Number);
    internal sealed record Room(int Index, string Area, string Name, int Slot, double X, double Y,
        int Izaro, int[] Links, Secret[] Secrets)
    {
        public bool Has(string id) => Secrets.Any(s => s.Id == id);
    }
    internal sealed record Edge(int From, int To, string Kind);
    internal sealed record Graph(Room[] Rooms, Edge[] Edges, int[] Shortest, int[] Shrines, int[] Keys);

    // Listing reads WorldAreas and all four layouts. Share that work across tabs and visitors.
    static readonly object Gate = new();
    static readonly Dictionary<uint, Graph[]> Cache = new();
    internal static Graph Get(uint seed, int tier)
    {
        lock (Gate)
        {
            if (!Cache.TryGetValue(seed, out var graphs))
            {
                var rows = LabyrinthDay.Listing(seed, false).Where(r => (string?)r["type"] == "room").ToList();
                graphs = Enumerable.Range(1, 4).Select(t => Build(rows.Where(r => (int)r["tier"]! == t)
                    .Select(r => new Room((int)r["index"]!, (string?)r["area"] ?? "", (string?)r["name"] ?? "",
                        (int)r["slot"]!, (float)r["x"]!, (float)r["y"]!, (int)r["izaro"]!,
                        r["links"]!.AsArray().Select(l => (int)l!).Where(l => l >= 0).ToArray(),
                        r["secrets"]!.AsArray().Select(s => new Secret((string)s!["id"]!, (int)s["number"]!)).ToArray()))
                    .ToArray())).ToArray();
                if (Cache.Count >= 16) Cache.Remove(Cache.Keys.First());
                Cache.Add(seed, graphs);
            }
            return graphs[tier - 1];
        }
    }

    static Graph Build(Room[] rooms)
    {
        var edges = new List<Edge>();
        foreach (var a in rooms)
        foreach (int to in a.Links.Where(i => i > a.Index).Distinct())
        {
            var b = rooms[to];
            bool passage = a.Secrets.Any(s => s.Id == "SecretPassage" && b.Secrets.Contains(s));
            if (passage) edges.Add(new(a.Index, to, "secret"));
            if (passage && a.Links.Count(i => i == to) == 1) continue;
            // The side branch to the key and the way back to the previous section stay open.
            bool gold = (a.Has("GoldDoor") || a.Has("GoldDoorModal")) && !b.Has("GoldKey");
            edges.Add(new(a.Index, to, gold ? "gold" : "normal"));
        }
        int[] Route(params string[] goals)
        {
            int mask = 0;
            foreach (var r in rooms.Where(r => goals.Any(r.Has))) mask |= 1 << r.Index;
            int Visit(int bits, int i) => bits | (mask & (1 << i)) |
                (rooms[i].Has("GoldKey") ? 1 << (24 + rooms[i].Slot) : 0);
            var start = (At: 0, Bits: Visit(0, 0));
            var queue = new Queue<(int At, int Bits)>();
            var previous = new Dictionary<(int At, int Bits), (int At, int Bits)> { [start] = start };
            queue.Enqueue(start);
            while (queue.TryDequeue(out var cur))
            {
                if (rooms[cur.At].Izaro == 3)
                {
                    if ((cur.Bits & mask) != mask) continue;
                    var path = new List<int>();
                    while (cur != start) { path.Add(cur.At); cur = previous[cur]; }
                    path.Add(0);
                    path.Reverse();
                    return path.ToArray();
                }
                foreach (var e in edges)
                {
                    if (e.From != cur.At && e.To != cur.At) continue;
                    int next = e.From == cur.At ? e.To : e.From;
                    if (rooms[next].Slot < rooms[cur.At].Slot) continue;
                    if (e.Kind == "gold" && (cur.Bits & (1 << (24 + rooms[e.From].Slot))) == 0) continue;
                    var state = (next, Visit(cur.Bits, next));
                    if (previous.TryAdd(state, cur)) queue.Enqueue(state);
                }
            }
            return [];
        }
        return new(rooms, edges.ToArray(), Route(), Route("Hidden"), Route("GoldKey", "SilverKey", "Argus"));
    }
}

public sealed partial class WebEditorServer
{
    internal static async Task ServeLabyrinth(HttpListenerContext ctx)
    {
        var q = ctx.Request.QueryString;
        int tier = Array.IndexOf(new[] { "normal", "cruel", "merciless", "uber" }, q["difficulty"] ?? "normal") + 1;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var date = today;
        if (tier == 0 || (q["date"] is string raw && (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", out date)
            || date < new DateOnly(1970, 1, 1) || date > today.AddYears(1))))
        {
            await WriteJsonAsync(ctx, 400, new { Code = "invalid_date_or_tier" });
            return;
        }
        uint seed = date == today ? LabyrinthDay.Seed : LabyrinthDay.SeedOf(date);
        var graph = LabyrinthMap.Get(seed, tier);
        await WriteJsonAsync(ctx, 200, new { seed, date, reset = DateTime.UtcNow.Date.AddDays(1), graph });
    }
}
