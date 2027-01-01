using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mtx = GameServer.Core.Protocol.Instance.InstanceMicrotransactions;

namespace BalanceStudio;

internal sealed partial class CosmeticOutfitsService
{
    // Tags are local to the text format. No transient record IDs or player/skill keys leave the server.
    internal const byte Extra = 254, Skill = 255;
    internal const int MaxPieces = 96, MaxCode = 1600;
    internal sealed record Piece(byte Slot, uint Hash, byte Option = 0, uint Gem = 0, byte SkillType = 0);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record Saved(string Name, string Code);
    internal sealed class Rejected(string reason) : Exception
    {
        internal string Reason { get; } = reason;
    }

    internal static bool WornSlot(byte slot) => slot is > 0 and < Mtx.SlotCount and not (16 or 17 or 22 or 23);

    static void CheckPieces(Piece[] pieces)
    {
        if (pieces.Length is 0 or > MaxPieces) throw new Rejected("size");
        HashSet<(byte Slot, uint Gem, byte Type)> seen = [];
        foreach (var p in pieces)
        {
            if (p.Slot == Skill ? p.Gem == 0 || p.Option != 0 : p.Gem != 0 || p.SkillType != 0 || p.Slot != Extra && !WornSlot(p.Slot))
                throw new Rejected("slot");
            if (p.Hash == 0 && !(p.Slot == Mtx.PortalSlot && p.Option is 1 or 2)) throw new Rejected("hash");
            if (p.Slot != Extra && !seen.Add((p.Slot, p.Gem, p.SkillType))) throw new Rejected("duplicate");
        }
    }

    internal static string Encode(Piece[] pieces)
    {
        CheckPieces(pieces);
        byte[] bytes = new byte[1 + pieces.Sum(p => p.Slot == Skill ? 10 : 6) + 8];
        bytes[0] = (byte)pieces.Length;
        int n = 1;
        foreach (var p in pieces)
        {
            bytes[n++] = p.Slot;
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(n), p.Hash);
            n += 4;
            bytes[n++] = p.Slot == Skill ? p.SkillType : p.Option;
            if (p.Slot == Skill)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(n), p.Gem);
                n += 4;
            }
        }
        SHA256.HashData(bytes.AsSpan(0, n)).AsSpan(0, 8).CopyTo(bytes.AsSpan(n));
        return "BSO1." + Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    internal static Piece[] Decode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length is < 25 or > MaxCode || !code.StartsWith("BSO1.", StringComparison.Ordinal)
            || code.AsSpan(5).ContainsAnyExcept("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_"))
            throw new Rejected("code");
        string text = code[5..].Replace('-', '+').Replace('_', '/');
        byte[] bytes;
        try { bytes = Convert.FromBase64String(text.PadRight((text.Length + 3) / 4 * 4, '=')); }
        catch (FormatException) { throw new Rejected("code"); }
        int end = bytes.Length - 8;
        if (end < 7 || bytes[0] is 0 or > MaxPieces
            || !SHA256.HashData(bytes.AsSpan(0, end)).AsSpan(0, 8).SequenceEqual(bytes.AsSpan(end))) throw new Rejected("code");
        Piece[] parts = new Piece[bytes[0]];
        int n = 1;
        for (int i = 0; i < parts.Length; ++i)
        {
            if (end - n < 6) throw new Rejected("code");
            byte slot = bytes[n++];
            uint hash = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(n));
            n += 4;
            byte option = bytes[n++];
            if (slot != Skill) parts[i] = new(slot, hash, option);
            else
            {
                if (end - n < 4) throw new Rejected("code");
                parts[i] = new(slot, hash, 0, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(n)), option);
                n += 4;
            }
        }
        if (end != n || Encode(parts) != code) throw new Rejected("code");
        return parts;
    }

    static readonly object[] StoreLocks = Enumerable.Range(0, 64).Select(_ => new object()).ToArray();
    static readonly string DirectoryName = Path.Combine("data", "mods", "balance-studio-outfits");

    internal static string FileFor(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) throw new Rejected("player");
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(account.ToUpperInvariant()));
        return Path.Combine(DirectoryName, Convert.ToHexString(key) + ".json");
    }

    static List<Saved> ReadStore(string path)
    {
        if (new DirectoryInfo(DirectoryName).LinkTarget != null || new FileInfo(path).LinkTarget != null) throw new Rejected("storage");
        using var stream = Open();
        if (stream == null) return [];
        if (stream.Length is <= 0 or > 262144) throw new Rejected("storage");
        var rows = JsonSerializer.Deserialize<List<Saved>>(stream);
        if (rows == null || rows.Count > 100 || rows.Any(x => x == null || !ValidName(x.Name))
            || rows.DistinctBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Count() != rows.Count) throw new Rejected("storage");
        foreach (var row in rows)
        {
            try { Decode(row.Code); }
            catch (Rejected) { throw new Rejected("storage"); }
        }
        return rows;

        FileStream? Open()
        {
            try { return File.OpenRead(path); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
    }

    internal static bool ValidName(string? name) => StudioPlainName.Valid(name, 32);

    internal static Saved[] Store(string account, int limit, string? name = null, string? code = null, bool delete = false)
    {
        string path = FileFor(account);
        lock (StoreLocks[StringComparer.Ordinal.GetHashCode(path) & 63])
        {
            var rows = ReadStore(path);
            if (name == null) return [.. rows];
            if (!ValidName(name)) throw new Rejected("name");
            int at = rows.FindIndex(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
            if (delete)
            {
                if (at < 0) throw new Rejected("missing");
                rows.RemoveAt(at);
            }
            else
            {
                if (at >= 0) throw new Rejected("exists");
                if (rows.Count >= Math.Clamp(limit, 1, 100)) throw new Rejected("quota");
                if (code == null) throw new Rejected("code");
                Decode(code);
                rows.Add(new Saved(name, code));
            }
            BalanceJsonFile.Write(path, rows, JsonSerializerOptions.Default, _ => { });
            return [.. rows];
        }
    }
}
