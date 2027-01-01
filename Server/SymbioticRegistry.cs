using System.Security.Cryptography;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

// InventoryItem.Id is a grid handle. ContentData survives ground pickup, stash moves and
// CharacterSaves. A copy must get a new ItemId (or omit this key), never the issuing record.
internal sealed class SymbioticRegistry
{
    internal const string ItemKey = "balance-studio.symbiotic.itemId";
    internal const string Effect = "life30";
    internal sealed record Half(Guid ItemId, string ItemClass, string IssuedFingerprint);
    internal sealed record Pair(Guid PairId, string Account, string League, string EffectId, Half A, Half B);
    internal readonly record struct Link(Pair Pair, Half Half, bool IsA);
    readonly Dictionary<(string Account, string League, Guid Id), Link> _issued = [];
    readonly HashSet<Guid> _ids = [];
    readonly List<Pair> _pairs = [];
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly string _path;
    readonly Action<string> _log;

    internal SymbioticRegistry(string path, Action<string> log)
    {
        _path = path;
        _log = log;
        try
        {
            using var file = File.OpenRead(path);
            var pairs = JsonSerializer.Deserialize<List<Pair>>(file, Json) ?? throw new InvalidDataException();
            foreach (var pair in pairs)
            {
                Validate(pair);
                Index(pair);
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    internal static Guid Id(Item item) =>
        Guid.TryParseExact(item.ContentData?.GetValueOrDefault(ItemKey), "N", out var id) ? id : Guid.Empty;

    // The note can revoke a match but can never grant one. Socketed gems and links
    // are intentionally outside the identity of the issued rare.
    static string Fingerprint(Item item) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
    {
        item.TypeHash, item.ItemLevel, item.NameWords, item.FracturedCount, item.Mods, item.Note
    })));

    internal static Half Describe(ItemDrops.Drop d) => new(Id(d.Item), d.Type.Class, Fingerprint(d.Item));

    void Validate(Pair p)
    {
        if (p is not { A: not null, B: not null, EffectId: Effect } || string.IsNullOrWhiteSpace(p.Account)
            || string.IsNullOrWhiteSpace(p.League) || p.PairId == Guid.Empty || p.A.ItemId == Guid.Empty || p.B.ItemId == Guid.Empty
            || p.A.ItemId == p.B.ItemId || p.PairId == p.A.ItemId || p.PairId == p.B.ItemId
            || _ids.Contains(p.PairId) || _ids.Contains(p.A.ItemId) || _ids.Contains(p.B.ItemId)
            || p.A.IssuedFingerprint is not { Length: 64 } || p.B.IssuedFingerprint is not { Length: 64 })
            throw new InvalidDataException("Invalid or conflicting Symbiotic issuance");
    }

    void Index(Pair p)
    {
        _ids.Add(p.PairId);
        _ids.Add(p.A.ItemId);
        _ids.Add(p.B.ItemId);
        _issued.Add((p.Account, p.League, p.A.ItemId), new(p, p.A, true));
        _issued.Add((p.Account, p.League, p.B.ItemId), new(p, p.B, false));
        _pairs.Add(p);
    }

    internal void Issue(Pair p)
    {
        lock (_issued)
        {
            Validate(p);
            // Atomic replacement first. A failed write cannot authorize a half in memory.
            BalanceJsonFile.Write(_path, _pairs.Append(p), Json, _log);
            Index(p);
        }
    }

    internal Link? Lookup(string account, string league, Item item)
    {
        var id = Id(item);
        if (id == Guid.Empty || item is not { Rarity: ItemRarity.Rare, Mirrored: false, Split: false }) return null;
        Link link;
        lock (_issued)
            if (!_issued.TryGetValue((account, league, id), out link)) return null;
        return link.Half.IssuedFingerprint == Fingerprint(item) ? link : null;
    }
}
