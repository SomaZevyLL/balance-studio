using System.Text;

namespace BalanceStudio;

/// <summary>
/// Optional workstation-only art. There is no client, extractor or network dependency on the request path.
/// The index is read once per editor. No user-controlled string is ever used as a file path.
/// </summary>
internal sealed class LocalSpritePack(string modFolder)
{
    readonly string _file = Path.Combine(modFolder, "Tools", "Sprites.local.pack");
    readonly Lazy<Dictionary<string, (long Offset, int Size)>> _entries =
        new(() => ReadIndex(Path.Combine(modFolder, "Tools", "Sprites.local.pack")));

    static Dictionary<string, (long, int)> ReadIndex(string file)
    {
        try
        {
            using var input = new BinaryReader(File.OpenRead(file), Encoding.UTF8);
            if (!input.ReadBytes(4).AsSpan().SequenceEqual("BSI1"u8)) return [];
            long offset = input.ReadInt64();
            if (offset < 12 || offset > input.BaseStream.Length - 4 || input.BaseStream.Length - offset > 16_777_216)
                return [];
            input.BaseStream.Position = offset;
            int count = input.ReadInt32();
            if (count is < 1 or > 50000) return [];
            var entries = new Dictionary<string, (long, int)>(count, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < count; i++)
            {
                string key = input.ReadString();
                long start = input.ReadInt64();
                int size = input.ReadInt32();
                if (key.Length > 220 || start < 12 || size is < 32 or > 2_000_000 || start > offset - size)
                    return [];
                entries[key] = (start, size);
            }
            return entries;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            return [];
        }
    }

    public async Task<byte[]?> ReadAsync(string art)
    {
        if (!_entries.Value.TryGetValue(art, out var entry)) return null;
        try
        {
            using var file = File.OpenHandle(_file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, FileOptions.Asynchronous);
            byte[] png = new byte[entry.Size];
            int done = 0;
            while (done < png.Length)
            {
                int n = await RandomAccess.ReadAsync(file, png.AsMemory(done), entry.Offset + done).ConfigureAwait(false);
                if (n == 0) return null;
                done += n;
            }
            return IconCatalog.TryReadPngSize(png, out int w, out int h) && w <= 1024 && h <= 1024 ? png : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
