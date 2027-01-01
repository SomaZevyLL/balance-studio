using GameServer.Core.Protocol.Instance;
using System.Text.Json;
using System.Net;

namespace BalanceStudio;

internal sealed record Design(string Base, string Rarity, int ItemLevel, int Quality, string Sockets,
    string[] States, ItemCrafter.SpecMod[] Mods, string? Unique = null, bool Free = false, int Seed = 1, bool Foulborn = false, int? Reflect = null);
internal sealed record Blueprint(Guid Id, string Label, Design Item);
internal sealed record Delivery(Guid Id, string Account, string Character, Design Item, bool Processing = false, string? PreviewHash = null);
internal sealed record Library(List<Blueprint> Items, List<Delivery> Pending);

internal sealed partial class ItemBuilder(UniqueCatalogBridge uniques, Action<string> log)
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

    void Write(Library library) => BalanceJsonFile.Write(FileName, library, JsonSerializerOptions.Default, log);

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

    internal object Options(string id, string[] states, string? unique, int seed, bool foulborn = false)
    {
        var items = Program.Items;
        var b = items.Find(id) ?? throw new InvalidDataException();
        var list = Sources(b, Influence(states)).Rows.ToList();
        Item? template = string.IsNullOrEmpty(unique) ? null : Template(unique, id, seed, foulborn);
        var initial = new List<ItemCrafter.SpecMod>();
        foreach (var m in template?.Mods ?? ItemCatalog.Create(b, random: new Random(seed)).Mods)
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
                Stats = x.Mod.Stats.Select((s, j) =>
                {
                    var range = Range(template, x.Mod, j, Section(x.Kind));
                    return new { s.Name, range.Min, range.Max };
                })
            }));
        var cap = ItemCapacity.Of(Program.Rolls, ItemCatalog.Create(b, random: new Random(seed)) with { Rarity = ItemRarity.Rare });
        return new { Ok = true, options, initial, cap.Prefix, cap.Suffix, Sources = ExtraFamilies,
            Reflect = ItemRolls.CanReflect(b), Foulborn = template != null &&
                MutatedUniqueCatalog.HasFoulborn(uniques.ByKey(unique!)!.Name, items.Mods) };
    }

    internal Item Build(Design d)
    {
        if (string.IsNullOrWhiteSpace(d.Base) || Program.Items.Find(d.Base) is not { } b || b.Id != d.Base
            || d.Rarity is not ("normal" or "magic" or "rare" or "unique") || d.ItemLevel is < 1 or > 100
            || d.Quality is < 0 or > 30 || d.Quality > 0 && !b.Components.Contains("Quality")
            || d.States == null || d.Sockets == null || d.Mods is not { Length: <= 48 }
            || d.Sockets.Any(c => !"RGBWA ".Contains(c))) throw new InvalidDataException();
        if (d.Foulborn && d.Rarity != "unique" || d.Reflect != null && d.Rarity != "rare"
            || !ItemCrafter.Craftable(Program.Items, b) && d.Rarity != "unique") throw new InvalidDataException();
        var allowed = Sources(b, Influence(d.States)).Rows.ToDictionary(x => x.Mod.Id, x => Section(x.Kind), StringComparer.Ordinal);
        var u = d.Rarity == "unique" ? Template(d.Unique ?? "", d.Base, d.Seed, d.Foulborn) : null;
        var original = u ?? ItemCatalog.Create(b, random: new Random(d.Seed));
        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var native in original.Mods)
            if (native.Section != ModSection.Hidden && Program.Items.Mods.ByHash(native.Hash) is { } row)
            {
                allowed[row.Id] = native.Section.ToString().ToLowerInvariant();
                if (d.Foulborn && FoulbornOverlays.Allowed(row)) required.Add(row.Id);
            }
        foreach (var m in d.Mods)
        {
            if (m == null || string.IsNullOrEmpty(m.Id) || !allowed.TryGetValue(m.Id, out var section) || section != m.Section
                || Program.Items.Mods.ById(m.Id) is not { } mod || m.Values?.Count != mod.Stats.Count)
                throw new InvalidDataException();
            required.Remove(m.Id);
            for (int i = 0; i < m.Values.Count; i++)
            {
                var (min, max) = Range(u, mod, i, section);
                if (m.Values[i] < min || m.Values[i] > max) throw new InvalidDataException();
            }
        }
        if (required.Count != 0) throw new InvalidDataException("foulborn_pair");
        string layout = d.Sockets;
        bool nativeAbyss = u == null && d.Mods.Any(m => Program.Items.Mods.ById(m.Id)!.Stats.Any(
            x => x.Id == Stat.LocalHasXAbyssSockets));
        if (nativeAbyss && layout.Contains('A'))
        {
            if (layout.Split(' ').Any(group => group.Contains('A') && group != "A")) throw new InvalidDataException();
            layout = string.Join(" ", layout.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(group => group != "A"));
        }
        var spec = new ItemCrafter.Spec(d.Base, d.Rarity, d.ItemLevel, d.Quality, States: d.States,
            Sockets: layout.Replace('A', 'W'), Mods: d.Mods)
        {
            Reflect = d.Reflect, Foulborn = d.Foulborn, Unique = u == null ? null : uniques.ByKey(d.Unique!)!.Name
        };
        var item = ItemCrafter.Build(Program.Items, Program.Rolls, uniques.Catalog, JsonSerializer.Serialize(spec),
            d.ItemLevel, new Random(d.Seed), out var error) ?? throw new InvalidDataException(error);
        // ItemCrafter's base creation can draw armour defence from Random.Shared on this build.
        // Reproduce that roll through the native hook using the template seed, including in the delivery queue.
        if (b.Components.Contains("Armour") && item.DefenceBaseRoll != Item.SpecialDefenceBaseRoll)
            item = item with { DefenceBaseRoll = ItemCatalog.RollDefence(new Random(d.Seed)) };
        if (u != null)
            item = item with { Mods = [.. item.Mods, .. u.Mods.Where(m => m.Section == ModSection.Hidden)] };
        else if (!ItemCapacity.Fits(Program.Items, Program.Rolls, item)) throw new InvalidDataException("affix_limit");
        string colors = d.Sockets.Replace(" ", "");
        if (nativeAbyss)
        {
            if (colors.Contains('A') && item.Sockets.Count(s => s.Colour == SocketColour.Abyss) != colors.Count(c => c == 'A'))
                throw new InvalidDataException();
        }
        else if (colors.Contains('A'))
        {
            if (item.Sockets.Count != colors.Length) throw new InvalidDataException();
            item = item with { Sockets = item.Sockets.Select((s, i) =>
                colors[i] == 'A' && s.Colour != SocketColour.Abyss ? new ItemSocket(SocketColour.Abyss) : s).ToArray() };
        }
        return item;
    }

    internal object Preview(Design design)
    {
        var item = Build(design);
        return new
        {
            Ok = true, PreviewId = Remember(design, item), item.Foulborn, item.Mirrored,
            Sockets = item.Sockets.Select(s => s.Colour.ToString()),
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

    internal async Task<string> Give(string account, string character, Design design, Guid previewId)
    {
        var hash = VerifyPreview(previewId, design, consume: true);
        var ticket = new Delivery(Guid.NewGuid(), account, character, design, PreviewHash: hash);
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
        object? db = typeof(Saves).GetProperty("Db")?.GetValue(null);
        if (db?.GetType().GetProperty("InAtomic")?.GetValue(db) is not false) return "queued";

        var ticket = Read().Pending.FirstOrDefault(t => (id == null || t.Id == id) && Matches(player, t));
        if (ticket is null) return id == null ? "empty" : "queued";
        string receipt = $"bs.item.delivery.{ticket.Id:N}";
        Item item;
        try { item = Build(ticket.Item); }
        catch (InvalidDataException) { return "queued"; }
        if (ticket.PreviewHash != null && ticket.PreviewHash != Fingerprint(item)) return "queued";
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
