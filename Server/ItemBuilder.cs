using GameServer.Core.Protocol.Instance;
using System.Text.Json;
using System.Net;

namespace BalanceStudio;

internal sealed record Design(string Base, string Rarity, int ItemLevel, int Quality, string Sockets,
    string[] States, ItemCrafter.SpecMod[] Mods, string? Unique = null, bool Free = false, int Seed = 1);
internal sealed record Blueprint(Guid Id, string Label, Design Item);
internal sealed record Delivery(Guid Id, string Account, string Character, Design Item, bool Processing = false);
internal sealed record Library(List<Blueprint> Items, List<Delivery> Pending);

internal sealed class ItemBuilder(UniqueCatalogBridge uniques, Action<string> log)
{
    const string FileName = "data/mods/balance-studio-items.json";
    static readonly string[] Influences = ["shaper", "elder", "crusader", "redeemer", "hunter", "warlord"];
    static readonly object gate = new();
    internal Library Read()
    {
        lock (gate)
        {
            if (!File.Exists(FileName)) return new([], []);
            var library = JsonSerializer.Deserialize<Library>(File.ReadAllText(FileName)) ?? throw new InvalidDataException();
            // Legacy reservations could outlive the process. New claims use a transactional receipt.
            for (int i = 0; i < library.Pending.Count; i++)
                if (library.Pending[i].Processing) library.Pending[i] = library.Pending[i] with { Processing = false };
            return library;
        }
    }

    static void Write(Library library)
    {
        Directory.CreateDirectory("data/mods");
        string tmp = FileName + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(library));
        File.Move(tmp, FileName, true);
    }

    internal Blueprint[] Edit(Guid id, string? label, Design? design)
    {
        lock (gate)
        {
            var library = Read();
            if (id != Guid.Empty && library.Items.RemoveAll(x => x.Id == id) == 0) throw new InvalidDataException();
            if (design != null)
            {
                Build(design);
                library.Items.Insert(0, new(id == Guid.Empty ? Guid.NewGuid() : id,
                    string.IsNullOrWhiteSpace(label) ? Program.Items.Find(design.Base)!.Name : label.Trim(), design));
            }
            Write(library);
            return library.Items.ToArray();
        }
    }

    // Each bridge and builder lives for one mod load. Only the library is mutable.
    readonly Lazy<object> bases = new(() => Program.Items.All.Where(b => ItemCrafter.Craftable(Program.Items, b))
        .Select(b => new { b.Id, b.Name, b.Class, b.DropLevel, Quality = b.Components.Contains("Quality"),
            Sockets = Math.Min(6, (int)CurrencyEffects.SocketCapacity(ItemCatalog.Create(b), b)) })
        .OrderBy(b => b.Name).ToArray());
    readonly Lazy<object> uniqueRows = new(() => uniques.All.Select(u => new { u.Key, u.Name, Base = u.BaseTypeId }).ToArray());

    internal object Catalog() => new { Bases = bases.Value, Uniques = uniqueRows.Value, Library = Read().Items };

    static ItemInfluence Influence(string[] states)
    {
        var selected = states.Where(Influences.Contains).ToArray();
        if (selected.Length > 2 || states.Any(s => !Influences.Contains(s) && s is not ("corrupted" or "mirrored" or "split" or "synthesised")))
            throw new InvalidDataException();
        return selected.Aggregate(ItemInfluence.None, (v, s) => v | Enum.Parse<ItemInfluence>(s, true));
    }

    Item Unique(string key, string id, int seed) =>
        uniques.ByKey(key) is { } u && u.BaseTypeId == id && uniques.CreateUniqueItem(u, new Random(seed)) is { } item
            ? item : throw new InvalidDataException();

    internal object Options(string id, string[] states, string? unique, int seed)
    {
        var items = Program.Items;
        var b = items.Find(id) ?? throw new InvalidDataException();
        var list = new List<(ModCatalog.Mod Mod, string Kind)>();
        foreach (var m in b.Implicits ?? []) list.Add((m, "implicit"));
        foreach (var (m, _) in Program.Rolls.Pool(b, 100, Influence(states)))
            list.Add((m, m.GenerationType == 1 ? "prefix" : "suffix"));
        foreach (var recipe in Program.Bench.All.Where(r => r.Classes.Contains(b.ClassRow)))
        {
            if (recipe.Mod is { Domain: 9 } m) list.Add((m, "crafted"));
            if (recipe.Enchant is { } e) list.Add((e, "enchant"));
        }
        foreach (var m in items.Mods.All.Where(m => m.GenerationType is 5 or 10 or 21 or 22 && m.WeightFor(b.Tags) > 0))
            list.Add((m, m.GenerationType == 5 ? "corruption" : "enchant"));
        Item? template = string.IsNullOrEmpty(unique) ? null : Unique(unique, id, seed);
        var initial = new List<ItemCrafter.SpecMod>();
        foreach (var m in template?.Mods ?? ItemCatalog.Create(b).Mods)
        {
            if (m.Section == ModSection.Hidden || items.Mods.ByHash(m.Hash) is not { } mod) continue;
            list.Add((mod, template == null ? "implicit" : "unique"));
            initial.Add(new(mod.Id, m.Section.ToString().ToLowerInvariant(), m.Values));
        }
        var options = list.DistinctBy(x => x.Mod.Id)
            .GroupBy(x => (x.Kind, Family: x.Mod.Families.Count == 0 ? x.Mod.Id : string.Join(",", x.Mod.Families)))
            .SelectMany(g => g.OrderByDescending(x => x.Mod.Level).Select((x, i) => new
            {
                x.Mod.Id, x.Mod.Name, x.Mod.Level, x.Kind, g.Key.Family, Tier = i + 1,
                Affix = x.Mod.GenerationType, Text = uniques.Formatter.FormatMod(x.Mod),
                Stats = x.Mod.Stats.Select((s, j) => new { s.Name, x.Mod.RangeAt(j).Min, x.Mod.RangeAt(j).Max })
            }));
        return new { options, initial };
    }

    internal Item Build(Design d)
    {
        if (string.IsNullOrWhiteSpace(d.Base) || Program.Items.Find(d.Base) is not { } b || b.Id != d.Base
            || d.Rarity is not ("normal" or "magic" or "rare" or "unique") || d.ItemLevel is < 1 or > 100
            || d.Quality is < 0 or > 30 || d.Quality > 0 && !b.Components.Contains("Quality")
            || d.States == null || d.Sockets == null || d.Mods is not { Length: <= 48 }
            || d.Sockets.Any(c => !"RGBWA ".Contains(c))) throw new InvalidDataException();
        Influence(d.States);
        int[] counts = new int[3];
        foreach (var m in d.Mods)
        {
            if (m == null || string.IsNullOrEmpty(m.Id) || Program.Items.Mods.ById(m.Id) is not { } mod
                || m.Section is not ("implicit" or "explicit" or "enchant") || m.Values?.Count != mod.Stats.Count)
                throw new InvalidDataException();
            if (m.Section == "explicit" && mod.GenerationType is 1 or 2) counts[mod.GenerationType]++;
            for (int i = 0; i < m.Values.Count; i++)
            {
                var (min, max) = mod.RangeAt(i);
                if (m.Values[i] < Math.Min(min, max) || m.Values[i] > Math.Max(min, max)) throw new InvalidDataException();
            }
        }
        int limit = d.Rarity switch { "normal" => 0, "magic" => 1, _ => 3 };
        if (!d.Free && counts.Max() > limit) throw new InvalidDataException();
        var spec = new ItemCrafter.Spec(d.Base, d.Rarity, d.ItemLevel, d.Quality, States: d.States,
            Sockets: d.Sockets.Replace('A', 'W'), Mods: d.Mods);
        var item = ItemCrafter.Build(Program.Items, Program.Rolls, JsonSerializer.Serialize(spec),
            d.ItemLevel, new Random(d.Seed), out var error) ?? throw new InvalidDataException(error);
        if (d.Rarity == "unique")
        {
            var u = Unique(d.Unique ?? "", d.Base, d.Seed);
            item = u with { ItemLevel = item.ItemLevel, Quality = item.Quality, Sockets = item.Sockets, Links = item.Links,
                Mods = [.. item.Mods, .. u.Mods.Where(m => m.Section == ModSection.Hidden)],
                Corrupted = u.Corrupted || item.Corrupted, Mirrored = item.Mirrored, Split = item.Split,
                Synthesised = item.Synthesised, Influences = u.Influences | item.Influences };
        }
        string colors = d.Sockets.Replace(" ", "");
        if (colors.Contains('A')) item = item with { Sockets = item.Sockets.Select((s, i) =>
            colors[i] == 'A' ? new ItemSocket(SocketColour.Abyss) : s).ToArray() };
        return item;
    }

    internal object Preview(Design design)
    {
        var item = Build(design);
        return new
        {
            Name = design.Rarity == "unique" ? uniques.ByKey(design.Unique!)?.Name :
                design.Rarity == "rare" ? Program.Rolls.NameOf(item.NameWords) : "",
            Lines = item.Mods.Where(m => m.Section != ModSection.Hidden).Select(m => new
            {
                Section = m.Section.ToString().ToLowerInvariant(),
                Text = Program.Items.Mods.ByHash(m.Hash) is { } mod
                    ? uniques.Formatter.FormatMod(mod, m.Values.Select(v => (v, v)).ToArray()) : ""
            })
        };
    }

    internal async Task<string> Give(string account, string character, Design design)
    {
        Build(design);
        var ticket = new Delivery(Guid.NewGuid(), account, character, design);
        lock (gate)
        {
            var library = Read();
            library.Pending.Add(ticket);
            Write(library);
        }
        log($"queued {ticket.Id} {design.Base} for {character}");
        var player = StashAdminService.GetOnlinePlayers().FirstOrDefault(p => Matches(p, ticket));
        return player == null ? "queued" : await Claim(player, ticket.Id);
    }

    static bool Matches(Player p, Delivery ticket) => !p.Closed && !p.LeavingArea &&
        Program.CharacterName(p) == ticket.Character && PlayerTelemetryService.AccountOf(p) == ticket.Account;

    internal async Task<string> Claim(Player player, Guid? id = null)
    {
        // Nested Atomically joins the caller. A return from it would not imply a commit.
        // The script host does not reference GameServer.Storage directly.
        object db = typeof(Saves).GetProperty("Db")!.GetValue(null)!;
        if ((bool)db.GetType().GetProperty("InAtomic")!.GetValue(db)!) return "queued";

        var ticket = Read().Pending.FirstOrDefault(t => (id == null || t.Id == id) && Matches(player, t));
        if (ticket is null) return id == null ? "empty" : "queued";
        string receipt = $"bs.item.delivery.{ticket.Id:N}";
        var item = Build(ticket.Item);
        PlayerInventories.Stacking? change = null;
        PlayerInventories? inv = null;
        bool delivered = Saves.Atomically(() =>
        {
            if (!Matches(player, ticket)) return false;
            if (CharacterSaves.ModuleData(ticket.Character, receipt) == "1") return true;
            if (Game.HardcoreProgressBlocked(player)) return false;
            inv = PlayerInventories.For(ticket.Character, Program.Items);
            change = inv.TryReceive([item], Game.ShapeOf);
            if (change is null) return false;
            if (!CharacterSaves.ChangeModuleData(ticket.Character, receipt, _ => "1"))
                throw new InvalidOperationException("Failed to record item delivery.");
            // Pinned characters otherwise stay dirty in memory after a solo transaction.
            Saves.FlushSession(ticket.Character, null, player.Character.League);
            return true;
        });
        if (!delivered) return "queued";

        try
        {
            lock (gate)
            {
                var latest = Read();
                if (latest.Pending.RemoveAll(t => t.Id == ticket.Id) > 0) Write(latest);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            log($"delivery {ticket.Id} committed, queue cleanup deferred: {e.Message}");
        }
        if (change != null) log($"delivered {ticket.Id} {ticket.Item.Base} to {ticket.Character}");
        if (change != null && inv != null && !player.Closed)
        {
            try
            {
                const byte row = PlayerInventories.MainInventory;
                await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row),
                    inv.NextRevision(row), change.RemovedIds, change.AddedItems), "balance-studio item");
                await GameEvents.RunInventoryChanged(player, row);
            }
            catch (Exception e) { log($"delivery notification: {e.Message}"); }
        }
        return "delivered";
    }
}
