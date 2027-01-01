using System;
using System.Buffers.Binary;

namespace BalanceStudio;

// Only the small 2D textures used by the UI. Read the top mip from DDS DX10 RGBA or BC1.
// Other texture formats are intentionally skipped; a missing illustration is always optional.
public static class DdsSprites
{
    public static byte[] Convert(string art, byte[] dds)
    {
        ReadOnlySpan<byte> data = dds;
        if (data.Length < 148 || !data[..4].SequenceEqual("DDS "u8) || !data.Slice(84, 4).SequenceEqual("DX10"u8))
            return Array.Empty<byte>();
        int h = BinaryPrimitives.ReadInt32LittleEndian(data[12..]);
        int w = BinaryPrimitives.ReadInt32LittleEndian(data[16..]);
        int format = BinaryPrimitives.ReadInt32LittleEndian(data[128..]);
        if (w is < 1 or > 2048 || h is < 1 or > 2048) return Array.Empty<byte>();
        data = data[148..];
        if (format is 71 or 72)
        {
            if (data.Length < ((w + 3) / 4) * ((h + 3) / 4) * 8) return Array.Empty<byte>();
            data = ExpandBC1(data, w, h);
        }
        else if (format is not (28 or 29) || data.Length < w * h * 4) return Array.Empty<byte>();

        // Several item sheets use three 78px layers, padded to a multiple of four.
        bool sheet = (art.StartsWith("art/2ditems/gems/") || art.StartsWith("art/2ditems/flasks/"))
            && (w == 236 || w == 234) && (h == 80 || h == 78 || h == 156);
        int width = sheet ? 78 : w, height = sheet && h == 80 ? 78 : h;
        return Encode(data, w, 0, 0, width, height, sheet);
    }

    public static byte[] Crop(byte[] rgba, int stride, int left, int top, int right, int bottom)
    {
        if (stride is <= 0 or > 4096 || left < 0 || top < 0 || right <= left || bottom <= top ||
            right > stride || bottom > rgba.Length / (4 * stride))
            throw new ArgumentOutOfRangeException(nameof(right), "Invalid UI atlas rectangle.");
        return Encode(rgba, stride, left, top, right - left, bottom - top, false);
    }

    static byte[] Encode(ReadOnlySpan<byte> data, int w, int left, int top, int width, int height, bool sheet)
    {
        int scale = Math.Max(1, (Math.Max(width, height) + 191) / 192);
        int ow = (width + scale - 1) / scale, oh = (height + scale - 1) / scale;
        byte[] result = new byte[(1 + ow * 4) * oh];
        for (int y = 0; y < oh; y++)
        {
            int dest = y * (1 + ow * 4) + 1;
            for (int x = 0; x < ow; x++)
            {
                // Average in premultiplied alpha, so the edge stays clean on light backgrounds.
                int r = 0, g = 0, b = 0, alpha = 0, count = 0;
                for (int row = y * scale; row < Math.Min(height, (y + 1) * scale); row++)
                for (int col = x * scale; col < Math.Min(width, (x + 1) * scale); col++)
                {
                    int pr = 0, pg = 0, pb = 0, pa = 0;
                    for (int layer = sheet ? 2 : 0; layer >= 0; layer--)
                    {
                        int i = (((top + row) * w) + left + col + layer * width) * 4;
                        int a = data[i + 3], back = 255 - a;
                        pr = data[i] * a + (pr * back + 127) / 255;
                        pg = data[i + 1] * a + (pg * back + 127) / 255;
                        pb = data[i + 2] * a + (pb * back + 127) / 255;
                        pa = a + (pa * back + 127) / 255;
                    }
                    r += pr; g += pg; b += pb; alpha += pa; count++;
                }
                if (alpha > 0)
                {
                    result[dest] = (byte)Math.Min(255, (r + alpha / 2) / alpha);
                    result[dest + 1] = (byte)Math.Min(255, (g + alpha / 2) / alpha);
                    result[dest + 2] = (byte)Math.Min(255, (b + alpha / 2) / alpha);
                    result[dest + 3] = (byte)((alpha + count / 2) / count);
                }
                dest += 4;
            }
        }
        return StudioPng.EncodeRgbaPng(ow, oh, result);
    }

    static byte[] ExpandBC1(ReadOnlySpan<byte> data, int w, int h)
    {
        static void RGB(Span<byte> color, int v)
        {
            color[0] = (byte)((v >> 11) * 255 / 31);
            color[1] = (byte)(((v >> 5) & 63) * 255 / 63);
            color[2] = (byte)((v & 31) * 255 / 31);
            color[3] = 255;
        }
        var pixels = new byte[w * h * 4];
        Span<byte> palette = stackalloc byte[16];
        for (int y = 0; y < h; y += 4)
        for (int x = 0; x < w; x += 4)
        {
            int c0 = BinaryPrimitives.ReadUInt16LittleEndian(data);
            int c1 = BinaryPrimitives.ReadUInt16LittleEndian(data[2..]);
            uint codes = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
            data = data[8..];
            RGB(palette, c0);
            RGB(palette[4..], c1);
            for (int k = 0; k < 4; k++)
            {
                int a = palette[k], b = palette[4 + k];
                palette[8 + k] = (byte)(c0 > c1 ? (2 * a + b) / 3 : (a + b) / 2);
                palette[12 + k] = (byte)(c0 > c1 ? (a + 2 * b) / 3 : 0);
            }
            for (int i = 0; i < 16; i++, codes >>= 2)
            {
                int px = x + i % 4, py = y + i / 4;
                if (px < w && py < h)
                    palette.Slice((int)(codes & 3) * 4, 4).CopyTo(pixels.AsSpan((py * w + px) * 4));
            }
        }
        return pixels;
    }
}
