using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal static class DropSocketsEngine
{
    // All ordered partitions. The 63 possible non-empty layouts need no allocation during a roll.
    internal static readonly byte[][][][] LayoutsByMax = BuildLayouts();

    static byte[][][][] BuildLayouts()
    {
        var result = new byte[7][][][];
        for (int count = 1; count <= 6; count++)
        {
            var groups = new List<byte[]>[count + 1];
            for (int size = 1; size <= count; size++) groups[size] = [];
            for (int edges = 0; edges < 1 << (count - 1); edges++)
            {
                var layout = new List<byte> { 1 };
                for (int gap = 0; gap < count - 1; gap++)
                    if ((edges & (1 << gap)) != 0) layout[^1]++;
                    else layout.Add(1);
                groups[layout.Max()].Add(layout.ToArray());
            }
            result[count] = new byte[count + 1][][];
            for (int size = 1; size <= count; size++) result[count][size] = groups[size].ToArray();
        }
        return result;
    }

    static bool Selected(DropSocketsConfig c, Item item) => item.Rarity switch
    {
        ItemRarity.Normal => c.Normal,
        ItemRarity.Magic => c.Magic,
        ItemRarity.Rare => c.Rare,
        ItemRarity.Unique => c.Unique,
        _ => false,
    };

    static int Count(DropSocketsConfig c, int capacity, int old, Random rng)
    {
        int max = Math.Min(c.MaxSockets, capacity);
        int min = Math.Min(c.MinSockets, max);
        return c.Mode switch
        {
            "links_only" => old,
            "cap" => Math.Min(old, max),
            "raise" when old >= min => old,
            _ => min == max ? min : rng.Next(min, max + 1),
        };
    }

    internal static IReadOnlyList<byte> Layout(DropSocketsConfig c, int count, Item item, bool forceLinked, Random rng)
    {
        if (forceLinked || c.LinkMode == "full") return LayoutsByMax[count][count][0];
        if (c.LinkMode == "none") return LayoutsByMax[count][1][0];
        var current = item.Links;
        bool same = count == item.Sockets.Count && current is { Count: > 0 };
        int largest = current is { Count: > 0 } ? Math.Min(count, (int)current.Max()) : 1;
        int target;
        if (c.LinkMode == "retail")
        {
            if (same && c.Mode is "raise" or "cap") return current!;
            var stock = ItemCatalog.RollSocketLinks(count, rng);
            if (c.Mode == "raise" && stock.Max() < largest || c.Mode == "cap" && stock.Max() > largest)
                target = largest;
            else return stock;
        }
        else
        {
            int max = Math.Min(c.MaxLinks, count);
            int min = Math.Min(c.MinLinks, max);
            if (c.Mode == "raise" && largest >= min)
            {
                if (same) return current!;
                target = largest;
            }
            else if (c.Mode == "cap")
            {
                if (same && largest <= max) return current!;
                target = Math.Min(largest, max);
            }
            else target = min == max ? min : rng.Next(min, max + 1);
        }
        var layouts = LayoutsByMax[count][Math.Clamp(target, 1, count)];
        return layouts.Length == 1 ? layouts[0] : layouts[rng.Next(layouts.Length)];
    }

    internal static Item Apply(ItemCatalog catalog, Item item, DropSocketsConfig c, Random rng)
    {
        if (!c.Enabled || !Selected(c, item) || !PerfectRollsEngine.CanEdit(item, c.MinItemLevel)
            || item.Sockets.Count > 6 || catalog.ByHash(item.TypeHash) is not { Quest: null } type
            || type.HasOneSocket || ItemCatalog.ResonatorSockets(type) != 0
            || type.Id == AbyssJewels.StygianVise || type.Id.EndsWith("/BeltAbyss", StringComparison.Ordinal)
            || (item.Rarity == ItemRarity.Unique && type.Id.EndsWith("/BodyInt1", StringComparison.Ordinal))
            || !type.Components.Contains("Sockets")) return item;
        for (int i = 0; i < item.Sockets.Count; i++)
        {
            var socket = item.Sockets[i];
            if (socket.Gem is not null || socket.Colour is SocketColour.Abyss or SocketColour.Delve) return item;
        }
        int capacity = Math.Min(6, Math.Min(CurrencyEffects.SocketCapacity(item, type),
            CurrencyEffects.LocalSocketCapacity(item, type, catalog.Mods)));
        if (capacity <= 0 || item.Sockets.Count > capacity) return item;

        var local = ItemModStats.Local(item, catalog.Mods);
        // Leave bespoke layouts and scripted socket colours to the core, including fixed white counts.
        if (local.ContainsKey(Stat.LocalHasNoSockets) || local.ContainsKey(Stat.LocalHasXSockets)
            || local.ContainsKey(Stat.LocalHasXAbyssSockets) || local.ContainsKey(Stat.LocalCannotHaveNonAbyssalSockets)
            || local.ContainsKey(Stat.LocalOneSocketEachColourOnly) || local.ContainsKey(Stat.LocalSixLinkedWhiteSockets)
            || local.ContainsKey(Stat.LocalSixLinkedSockets) || local.ContainsKey(Stat.LocalSixLinkedRandomSockets)
            || local.ContainsKey(Stat.LocalHasXWhiteSockets) || local.ContainsKey(Stat.LocalAllSocketsAreRed)
            || local.ContainsKey(Stat.LocalAllSocketsAreGreen) || local.ContainsKey(Stat.LocalAllSocketsAreBlue)) return item;
        bool forbidWhite = local.ContainsKey(Stat.LocalSocketsCannotBeWhite);
        bool allWhite = local.ContainsKey(Stat.LocalAllSocketsAreWhite);
        bool banAll = local.ContainsKey(Stat.LocalCannotHaveRedSockets) && local.ContainsKey(Stat.LocalCannotHaveGreenSockets)
            && local.ContainsKey(Stat.LocalCannotHaveBlueSockets);
        if (forbidWhite && (allWhite || banAll)) return item;
        int count = Count(c, capacity, item.Sockets.Count, rng);
        if (count == 0) return item;
        bool forceWhite = !forbidWhite && (allWhite || banAll || c.AllWhite && c.Mode != "links_only");
        ItemSocket[]? sockets = count != item.Sockets.Count ? new ItemSocket[count] : null;
        for (int i = 0; i < count; i++)
        {
            var old = i < item.Sockets.Count ? item.Sockets[i] : null;
            var colour = old?.Colour;
            if (c.Mode != "links_only")
            {
                if (forceWhite) colour = SocketColour.White;
                else if (old is null || forbidWhite && old.Colour == SocketColour.White
                    || CurrencyEffects.ColourBanned(item, catalog.Mods, old.Colour))
                {
                    var req = catalog.Requirements(type);
                    var draw = SocketColours.Roll(req, item.ItemLevel, item.Quality, rng, noWhite: forbidWhite);
                    colour = CurrencyEffects.ColourBanned(item, catalog.Mods, draw)
                        ? CurrencyEffects.AllowedColour(item, catalog.Mods, req, rng) : draw;
                }
            }
            if (colour is null) return item;
            if (old is null || colour.Value != old.Colour)
            {
                sockets ??= item.Sockets.ToArray();
                sockets[i] = new ItemSocket(colour.Value);
            }
            else if (sockets is not null) sockets[i] = old;
        }
        var links = Layout(c, count, item, local.ContainsKey(Stat.LocalAllSocketsLinked), rng);
        if (sockets is null && item.Links is not null && item.Links.SequenceEqual(links)) return item;
        return item with { Sockets = sockets ?? item.Sockets, Links = links };
    }
}
