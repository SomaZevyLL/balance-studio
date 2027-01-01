using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace BalanceStudio;

// Shared by the in-memory gem compositor and the optional workstation sprite pack builder.
internal static class StudioPng
{
    static readonly uint[] CrcTable = BuildCrcTable();

    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }

    static uint Crc32(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        uint c = 0xFFFFFFFFu;
        for (int i = 0; i < a.Length; i++) c = CrcTable[(c ^ a[i]) & 0xFF] ^ (c >> 8);
        for (int i = 0; i < b.Length; i++) c = CrcTable[(c ^ b[i]) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }

    internal static byte[] EncodeRgbaPng(int w, int h, byte[] filteredRaw)
    {
        using var ms = new MemoryStream(filteredRaw.Length / 2 + 128);
        ReadOnlySpan<byte> pngSig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        ms.Write(pngSig);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[..4], (uint)w);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.Slice(4, 4), (uint)h);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // RGBA
        ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        WriteChunk(ms, "IHDR"u8, ihdr);

        byte[] compressed;
        using (var cms = new MemoryStream())
        {
            using (var z = new ZLibStream(cms, CompressionLevel.Optimal, leaveOpen: true))
                z.Write(filteredRaw, 0, filteredRaw.Length);
            compressed = cms.ToArray();
        }
        WriteChunk(ms, "IDAT"u8, compressed);
        WriteChunk(ms, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return ms.ToArray();
    }

    static void WriteChunk(Stream s, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf, (uint)data.Length);
        s.Write(buf);
        s.Write(type);
        if (!data.IsEmpty) s.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(buf, Crc32(type, data));
        s.Write(buf);
    }
}
