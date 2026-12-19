using System.Buffers.Binary;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GameServer.Core;

namespace BalanceStudio;

/// <summary>
/// 2D item art for Balance Studio UIs. Resolves ItemVisualIdentity.DDSFile paths (Art/2DItems/...) from client.db
/// and serves them as PNG through a strict-whitelist disk cache (data/mods/balance-studio-icon-cache/).
/// The client has no local DDS/Bundles2 decoder reachable from the mod, so PNGs are pulled once from the official
/// CDN (web.poecdn.com/image/&lt;path&gt;.png) and cached; offline/404 yields a miss and the UI shows an SVG placeholder.
/// </summary>
public static class IconCatalog
{
    public static readonly string CacheDir = Path.Combine("data", "mods", "balance-studio-icon-cache");
    const string CdnBase = "https://web.poecdn.com/image/";
    static readonly Regex ArtRegex = new(@"^Art/(2DItems|2DArt)/[A-Za-z0-9_\-]+(/[A-Za-z0-9_\-]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static readonly object Gate = new();
    static bool _loaded;
    static Dictionary<ushort, string> _byHash = new();
    static Dictionary<string, string> _baseById = new(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, string> _baseByName = new(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, string> _gemByName = new(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, string> _uniqueByName = new(StringComparer.OrdinalIgnoreCase);

    static readonly HttpClient Http = CreateClient();
    static readonly SemaphoreSlim Fetching = new(4, 4);
    static readonly Dictionary<string, DateTime> Misses = new(StringComparer.Ordinal);
    static readonly TimeSpan MissTtl = TimeSpan.FromMinutes(30);

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (LocalExile BalanceStudio icon cache)");
        return c;
    }

    /// <summary>Normalises and strictly validates an art path. Returns null unless it is Art/2DItems/... or Art/2DArt/...</summary>
    public static string? NormalizeArt(string? art)
    {
        if (string.IsNullOrWhiteSpace(art) || art.Length > 220) return null;
        string a = art.Trim().Replace('\\', '/');
        if (a.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) || a.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            a = a[..^4];
        return ArtRegex.IsMatch(a) ? a : null;
    }

    static void Ensure()
    {
        if (_loaded) return;
        lock (Gate)
        {
            if (_loaded) return;
            try
            {
                if (ClientTables.Has("ItemVisualIdentity"))
                {
                    var vis = ClientTables.Table("ItemVisualIdentity");
                    var artByRow = new string?[vis.Count];
                    for (int i = 0; i < vis.Count; i++)
                    {
                        string? dds = vis[i].TextOrNull("DDSFile");
                        if (NormalizeArt(dds) is { } n)
                        {
                            artByRow[i] = n;
                            int h = vis[i].Int("HASH16");
                            if (h > 0) _byHash.TryAdd((ushort)h, n);
                        }
                    }

                    if (ClientTables.Has("BaseItemTypes"))
                    {
                        var bases = ClientTables.Table("BaseItemTypes");
                        for (int i = 0; i < bases.Count; i++)
                        {
                            int v = bases[i].Int("ItemVisualIdentity");
                            if (v < 0 || v >= artByRow.Length || artByRow[v] is not { } art) continue;
                            string? id = bases[i].TextOrNull("Id");
                            string? name = bases[i].TextOrNull("Name");
                            if (!string.IsNullOrEmpty(id)) _baseById.TryAdd(id, art);
                            if (!string.IsNullOrEmpty(name)) _baseByName.TryAdd(name, art);
                        }

                        if (ClientTables.Has("SkillGems"))
                        {
                            var skillGems = ClientTables.Table("SkillGems");
                            for (int i = 0; i < skillGems.Count; i++)
                            {
                                int b = skillGems[i].Int("BaseItemTypesKey");
                                if (b < 0 || b >= bases.Count) continue;
                                int v = bases[b].Int("ItemVisualIdentity");
                                if (v < 0 || v >= artByRow.Length || artByRow[v] is not { } art) continue;
                                string? name = bases[b].TextOrNull("Name");
                                if (!string.IsNullOrEmpty(name)) _gemByName.TryAdd(name, art);
                            }
                        }
                    }

                    if (ClientTables.Has("UniqueStashLayout") && ClientTables.Has("Words"))
                    {
                        var layout = ClientTables.Table("UniqueStashLayout");
                        var words = ClientTables.Table("Words");
                        for (int i = 0; i < layout.Count; i++)
                        {
                            int w = layout[i].Int("WordsKey"), v = layout[i].Int("ItemVisualIdentityKey");
                            if (w < 0 || w >= words.Count || v < 0 || v >= artByRow.Length || artByRow[v] is not { } art) continue;
                            if (layout[i].Bool("IsAlternateArt")) continue;
                            if (words[w].TextOrNull("Text") is { Length: > 0 } nm) _uniqueByName.TryAdd(nm, art);
                        }
                    }
                }
            }
            catch
            {
                // Missing/changed tables: icons simply fall back to placeholders.
            }
            _loaded = true;
        }
    }

    public static string ByHash(ushort hash) { Ensure(); return _byHash.TryGetValue(hash, out var a) ? a : ""; }
    public static string ByBaseId(string? id) { Ensure(); return id is not null && _baseById.TryGetValue(id, out var a) ? a : ""; }
    public static string ByBaseName(string? name) { Ensure(); return name is not null && _baseByName.TryGetValue(name, out var a) ? a : ""; }

    /// <summary>Unique artwork by item name (UniqueStashLayout), falling back to its base type id/name.</summary>
    public static string ForUnique(string? name, string? baseTypeId = null, string? baseName = null)
    {
        Ensure();
        if (name is not null && _uniqueByName.TryGetValue(name, out var a)) return a;
        string b = ByBaseId(baseTypeId);
        return b.Length > 0 ? b : ByBaseName(baseName);
    }

    /// <summary>Gem art: prefers BaseItemTypes.Id, then SkillGems→BaseItemTypes.Name, then BaseItemTypes.Name.</summary>
    public static string ForGem(string? name, string? baseItemId = null)
    {
        Ensure();
        if (!string.IsNullOrEmpty(baseItemId) && _baseById.TryGetValue(baseItemId, out var byId))
            return byId;
        if (string.IsNullOrEmpty(name)) return "";
        if (_gemByName.TryGetValue(name, out var byGem)) return byGem;
        if (_baseByName.TryGetValue(name, out var byBase)) return byBase;
        // Transfigured names normally share the base gem art; fall back to the text before " of "
        int idx = name.IndexOf(" of ", StringComparison.OrdinalIgnoreCase);
        if (idx > 0)
        {
            string stem = name[..idx];
            if (_gemByName.TryGetValue(stem, out var stemGem)) return stemGem;
            if (_baseByName.TryGetValue(stem, out var stemBase)) return stemBase;
        }
        return "";
    }

    // Public notes and offline exports must never trigger remote downloads.
    internal static string? CachedIcon(string art)
    {
        if (NormalizeArt(art) is not { } key) return null;
        try
        {
            var file = new FileInfo(CacheFile(key));
            if (!file.Exists || file.Length > 131072) return null;
            var bytes = File.ReadAllBytes(file.FullName);
            return TryReadPngSize(bytes, out _, out _) ? "data:image/png;base64," + Convert.ToBase64String(bytes) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    static string CacheFile(string art)
    {
        string hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(art))).ToLowerInvariant();
        return Path.Combine(CacheDir, hash + ".png");
    }

    static bool IsPng(byte[] b) => b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;

    /// <summary>Returns (200, png) from disk cache or the CDN; (400, null) for a rejected path; (404, null) when unavailable.</summary>
    public static async Task<(int Status, byte[]? Png)> GetPngAsync(string? rawArt)
    {
        string? art = NormalizeArt(rawArt);
        if (art is null) return (400, null);
        return await Coalesce(art, LoadPngAsync).ConfigureAwait(false);
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Task<(int, byte[]?)>>> flights = new();

    internal static async Task<(int, byte[]?)> Coalesce(string art, Func<string, Task<(int, byte[]?)>> load)
    {
        var flight = flights.GetOrAdd(art, key => new Lazy<Task<(int, byte[]?)>>(() => load(key)));
        try { return await flight.Value.ConfigureAwait(false); }
        finally { flights.TryRemove(new KeyValuePair<string, Lazy<Task<(int, byte[]?)>>>(art, flight)); }
    }

    static async Task<(int, byte[]?)> LoadPngAsync(string art)
    {
        string file = CacheFile(art);
        try
        {
            if (File.Exists(file))
            {
                byte[] cached = await File.ReadAllBytesAsync(file).ConfigureAwait(false);
                // Auto-repair PNGs previously written with a UTF-8 encoded 0x89 signature (0xC2 0x89 ...)
                if (cached.Length > 9 && cached[0] == 0xC2 && cached[1] == 0x89 && cached[2] == 0x50 && cached[3] == 0x4E && cached[4] == 0x47)
                {
                    cached = cached[1..];
                    try
                    {
                        string tmp = file + "." + Environment.CurrentManagedThreadId + ".tmp";
                        await File.WriteAllBytesAsync(tmp, cached).ConfigureAwait(false);
                        File.Move(tmp, file, overwrite: true);
                    }
                    catch { }
                }
                if (IsPng(cached))
                {
                    if (IsThreeTileSprite(art, cached))
                    {
                        byte[] composited = TryCompositeThreeTileSprite(art, cached);
                        if (!ReferenceEquals(composited, cached))
                        {
                            try
                            {
                                string tmp = file + "." + Environment.CurrentManagedThreadId + ".tmp";
                                await File.WriteAllBytesAsync(tmp, composited).ConfigureAwait(false);
                                File.Move(tmp, file, overwrite: true);
                            }
                            catch { }
                            return (200, composited);
                        }
                    }
                    return (200, cached);
                }
            }
        }
        catch { }

        lock (Misses)
        {
            if (Misses.TryGetValue(art, out var until) && until > DateTime.UtcNow) return (404, null);
        }

        await Fetching.WaitAsync().ConfigureAwait(false);
        try
        {
            using var resp = await Http.GetAsync(CdnBase + art + ".png").ConfigureAwait(false);
            if (resp.IsSuccessStatusCode)
            {
                byte[] data = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                if (IsPng(data) && data.Length < 2_000_000)
                {
                    data = TryCompositeThreeTileSprite(art, data);
                    try
                    {
                        Directory.CreateDirectory(CacheDir);
                        string tmp = file + "." + Environment.CurrentManagedThreadId + ".tmp";
                        await File.WriteAllBytesAsync(tmp, data).ConfigureAwait(false);
                        File.Move(tmp, file, overwrite: true);
                    }
                    catch { }
                    return (200, data);
                }
            }
        }
        catch { }
        finally { Fetching.Release(); }

        lock (Misses) Misses[art] = DateTime.UtcNow + MissTtl;
        return (404, null);
    }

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

    /// <summary>Fast IHDR dimension read without allocations.</summary>
    public static bool TryReadPngSize(ReadOnlySpan<byte> png, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (png.Length < 24 || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47)
            return false;
        if (!png.Slice(12, 4).SequenceEqual("IHDR"u8))
            return false;
        width = (int)BinaryPrimitives.ReadUInt32BigEndian(png.Slice(16, 4));
        height = (int)BinaryPrimitives.ReadUInt32BigEndian(png.Slice(20, 4));
        return width > 0 && height > 0;
    }

    static bool IsThreeTileSprite(string art, ReadOnlySpan<byte> png)
    {
        bool isGem = art.StartsWith("Art/2DItems/Gems/", StringComparison.OrdinalIgnoreCase);
        bool isFlask = art.StartsWith("Art/2DItems/Flasks/", StringComparison.OrdinalIgnoreCase);
        if (!isGem && !isFlask) return false;
        if (!TryReadPngSize(png, out int w, out int h)) return false;
        if (h > 512 || (w % 3) != 0) return false;
        int tw = w / 3;
        return isGem ? (tw == h) : (tw * 2 == h || tw == h);
    }

    /// <summary>
    /// PoE CDN serves active skill gems (Art/2DItems/Gems/..., e.g. 234x78 = 3 x 78x78) and flasks
    /// (Art/2DItems/Flasks/..., e.g. 234x156 = 3 x 78x156) as 3-tile horizontal sprite sheets:
    /// tile 0 (left) = front glass/filigree overlay, tile 1 (middle) = interior layer,
    /// tile 2 (right) = gemstone base / liquid fill. Composites them into a single tile RGBA PNG.
    /// Supports PNG color types 0 (Grayscale), 2 (RGB), 3 (Indexed PLTE+tRNS), 4 (Grayscale+Alpha), and 6 (RGBA).
    /// </summary>
    public static byte[] TryCompositeThreeTileSprite(string art, byte[] png)
    {
        if (!IsThreeTileSprite(art, png))
            return png;

        try
        {
            if (!TryDecodePngToRgba(png, out int w, out int h, out byte[] rgba))
                return png;

            int tw = w / 3;
            int stride = w * 4;

            // Composite tile 2 (base crystal / liquid) -> tile 1 (middle) -> tile 0 (front glass / filigree)
            int outStride = tw * 4;
            byte[] outRaw = new byte[h * (outStride + 1)];
            for (int y = 0; y < h; y++)
            {
                int outRowOff = y * (outStride + 1);
                outRaw[outRowOff] = 0; // filter None
                int srcRowOff = y * stride;
                for (int x = 0; x < tw; x++)
                {
                    int o2 = srcRowOff + (2 * tw + x) * 4;
                    int o1 = srcRowOff + (tw + x) * 4;
                    int o0 = srcRowOff + x * 4;

                    byte r = rgba[o2], g = rgba[o2 + 1], b = rgba[o2 + 2], a = rgba[o2 + 3];
                    BlendOver(ref r, ref g, ref b, ref a, rgba[o1], rgba[o1 + 1], rgba[o1 + 2], rgba[o1 + 3]);
                    BlendOver(ref r, ref g, ref b, ref a, rgba[o0], rgba[o0 + 1], rgba[o0 + 2], rgba[o0 + 3]);

                    int dst = outRowOff + 1 + x * 4;
                    outRaw[dst] = r;
                    outRaw[dst + 1] = g;
                    outRaw[dst + 2] = b;
                    outRaw[dst + 3] = a;
                }
            }

            return EncodeRgbaPng(tw, h, outRaw);
        }
        catch
        {
            return png;
        }
    }

    static bool TryDecodePngToRgba(byte[] png, out int w, out int h, out byte[] rgba)
    {
        w = 0;
        h = 0;
        rgba = Array.Empty<byte>();
        if (png.Length < 33 || !IsPng(png))
            return false;

        int pos = 8;
        byte bitDepth = 0, colorType = 0, compression = 0, filter = 0, interlace = 0;
        bool hasIhdr = false;
        byte[]? plte = null;
        byte[]? trns = null;
        using var idatStream = new MemoryStream();

        while (pos + 12 <= png.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos, 4));
            if (len > (uint)(png.Length - pos - 12)) return false;
            ReadOnlySpan<byte> type = png.AsSpan(pos + 4, 4);
            ReadOnlySpan<byte> chunk = png.AsSpan(pos + 8, (int)len);
            pos += 12 + (int)len;

            if (type.SequenceEqual("IHDR"u8))
            {
                if (chunk.Length < 13) return false;
                w = (int)BinaryPrimitives.ReadUInt32BigEndian(chunk[..4]);
                h = (int)BinaryPrimitives.ReadUInt32BigEndian(chunk.Slice(4, 4));
                bitDepth = chunk[8];
                colorType = chunk[9];
                compression = chunk[10];
                filter = chunk[11];
                interlace = chunk[12];
                if (w <= 0 || h <= 0 || w > 4096 || h > 4096) return false;
                if (compression != 0 || filter != 0 || interlace != 0) return false;
                hasIhdr = true;
            }
            else if (type.SequenceEqual("PLTE"u8))
            {
                plte = chunk.ToArray();
            }
            else if (type.SequenceEqual("tRNS"u8))
            {
                trns = chunk.ToArray();
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                idatStream.Write(chunk);
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                break;
            }
        }

        if (!hasIhdr || idatStream.Length == 0) return false;

        int samplesPerPixel = colorType switch
        {
            0 => 1, // Grayscale
            2 => 3, // RGB
            3 => 1, // Indexed Palette
            4 => 2, // Grayscale + Alpha
            6 => 4, // RGBA
            _ => 0,
        };
        if (samplesPerPixel == 0) return false;

        bool validDepth = colorType switch
        {
            0 => bitDepth is 1 or 2 or 4 or 8 or 16,
            2 => bitDepth is 8 or 16,
            3 => bitDepth is 1 or 2 or 4 or 8,
            4 => bitDepth is 8 or 16,
            6 => bitDepth is 8 or 16,
            _ => false,
        };
        if (!validDepth) return false;
        if (colorType == 3 && (plte is null || plte.Length < 3 || (plte.Length % 3) != 0)) return false;

        int scanlineBytes = (w * samplesPerPixel * bitDepth + 7) / 8;
        int rawExpected = h * (scanlineBytes + 1);
        byte[] raw = new byte[rawExpected];
        idatStream.Position = 0;
        using (var z = new ZLibStream(idatStream, CompressionMode.Decompress, leaveOpen: true))
        {
            int total = 0;
            while (total < rawExpected)
            {
                int n = z.Read(raw, total, rawExpected - total);
                if (n <= 0) break;
                total += n;
            }
            if (total < rawExpected) return false;
        }

        // Reconstruct unfiltered scanlines (all 5 standard PNG filters: 0=None, 1=Sub, 2=Up, 3=Average, 4=Paeth)
        byte[] unfiltered = new byte[h * scanlineBytes];
        int bpp = Math.Max(1, (samplesPerPixel * bitDepth + 7) / 8);
        for (int y = 0; y < h; y++)
        {
            int inOff = y * (scanlineBytes + 1);
            byte ft = raw[inOff];
            int outOff = y * scanlineBytes;
            for (int x = 0; x < scanlineBytes; x++)
            {
                int a = x >= bpp ? unfiltered[outOff + x - bpp] : 0;
                int b = y > 0 ? unfiltered[outOff - scanlineBytes + x] : 0;
                int c = (y > 0 && x >= bpp) ? unfiltered[outOff - scanlineBytes + x - bpp] : 0;
                int val = raw[inOff + 1 + x];
                int r = ft switch
                {
                    0 => val,
                    1 => (val + a) & 0xFF,
                    2 => (val + b) & 0xFF,
                    3 => (val + ((a + b) >> 1)) & 0xFF,
                    4 => (val + Paeth(a, b, c)) & 0xFF,
                    _ => -1,
                };
                if (r < 0) return false;
                unfiltered[outOff + x] = (byte)r;
            }
        }

        // Convert to 8-bit RGBA
        rgba = new byte[h * w * 4];
        if (colorType == 6 && bitDepth == 8)
        {
            Buffer.BlockCopy(unfiltered, 0, rgba, 0, rgba.Length);
            return true;
        }

        bool hasRgbTrns = colorType == 2 && trns is { Length: >= 6 };
        ushort trR = hasRgbTrns ? BinaryPrimitives.ReadUInt16BigEndian(trns.AsSpan(0, 2)) : (ushort)0;
        ushort trG = hasRgbTrns ? BinaryPrimitives.ReadUInt16BigEndian(trns.AsSpan(2, 2)) : (ushort)0;
        ushort trB = hasRgbTrns ? BinaryPrimitives.ReadUInt16BigEndian(trns.AsSpan(4, 2)) : (ushort)0;

        bool hasGrayTrns = colorType == 0 && trns is { Length: >= 2 };
        ushort trGray = hasGrayTrns ? BinaryPrimitives.ReadUInt16BigEndian(trns.AsSpan(0, 2)) : (ushort)0;

        int paletteCount = plte is not null ? plte.Length / 3 : 0;
        int maxSample = bitDepth < 8 ? (1 << bitDepth) - 1 : 255;

        for (int y = 0; y < h; y++)
        {
            int srcRow = y * scanlineBytes;
            int dstRow = y * w * 4;
            for (int x = 0; x < w; x++)
            {
                int dst = dstRow + x * 4;
                switch (colorType)
                {
                    case 6: // 16-bit RGBA
                    {
                        int s = srcRow + x * 8;
                        rgba[dst] = unfiltered[s];
                        rgba[dst + 1] = unfiltered[s + 2];
                        rgba[dst + 2] = unfiltered[s + 4];
                        rgba[dst + 3] = unfiltered[s + 6];
                        break;
                    }
                    case 2: // RGB (8 or 16 bit)
                    {
                        if (bitDepth == 8)
                        {
                            int s = srcRow + x * 3;
                            byte r = unfiltered[s], g = unfiltered[s + 1], b = unfiltered[s + 2];
                            rgba[dst] = r;
                            rgba[dst + 1] = g;
                            rgba[dst + 2] = b;
                            rgba[dst + 3] = (hasRgbTrns && r == trR && g == trG && b == trB) ? (byte)0 : (byte)255;
                        }
                        else
                        {
                            int s = srcRow + x * 6;
                            ushort r16 = BinaryPrimitives.ReadUInt16BigEndian(unfiltered.AsSpan(s, 2));
                            ushort g16 = BinaryPrimitives.ReadUInt16BigEndian(unfiltered.AsSpan(s + 2, 2));
                            ushort b16 = BinaryPrimitives.ReadUInt16BigEndian(unfiltered.AsSpan(s + 4, 2));
                            rgba[dst] = (byte)(r16 >> 8);
                            rgba[dst + 1] = (byte)(g16 >> 8);
                            rgba[dst + 2] = (byte)(b16 >> 8);
                            rgba[dst + 3] = (hasRgbTrns && r16 == trR && g16 == trG && b16 == trB) ? (byte)0 : (byte)255;
                        }
                        break;
                    }
                    case 3: // Indexed Palette (PLTE + optional tRNS)
                    {
                        int idx = ReadSubByteSample(unfiltered, srcRow, x, bitDepth);
                        if (idx < 0 || idx >= paletteCount) return false;
                        int p = idx * 3;
                        rgba[dst] = plte![p];
                        rgba[dst + 1] = plte[p + 1];
                        rgba[dst + 2] = plte[p + 2];
                        rgba[dst + 3] = (trns is not null && idx < trns.Length) ? trns[idx] : (byte)255;
                        break;
                    }
                    case 4: // Grayscale + Alpha (8 or 16 bit)
                    {
                        if (bitDepth == 8)
                        {
                            int s = srcRow + x * 2;
                            byte g = unfiltered[s];
                            rgba[dst] = g;
                            rgba[dst + 1] = g;
                            rgba[dst + 2] = g;
                            rgba[dst + 3] = unfiltered[s + 1];
                        }
                        else
                        {
                            int s = srcRow + x * 4;
                            byte g = unfiltered[s];
                            rgba[dst] = g;
                            rgba[dst + 1] = g;
                            rgba[dst + 2] = g;
                            rgba[dst + 3] = unfiltered[s + 2];
                        }
                        break;
                    }
                    case 0: // Grayscale (1, 2, 4, 8, or 16 bit)
                    {
                        if (bitDepth == 16)
                        {
                            int s = srcRow + x * 2;
                            ushort g16 = BinaryPrimitives.ReadUInt16BigEndian(unfiltered.AsSpan(s, 2));
                            byte g = (byte)(g16 >> 8);
                            rgba[dst] = g;
                            rgba[dst + 1] = g;
                            rgba[dst + 2] = g;
                            rgba[dst + 3] = (hasGrayTrns && g16 == trGray) ? (byte)0 : (byte)255;
                        }
                        else
                        {
                            int sample = ReadSubByteSample(unfiltered, srcRow, x, bitDepth);
                            byte g = bitDepth == 8 ? (byte)sample : (byte)((sample * 255 + (maxSample >> 1)) / maxSample);
                            rgba[dst] = g;
                            rgba[dst + 1] = g;
                            rgba[dst + 2] = g;
                            rgba[dst + 3] = (hasGrayTrns && sample == trGray) ? (byte)0 : (byte)255;
                        }
                        break;
                    }
                }
            }
        }

        return true;
    }

    static int ReadSubByteSample(byte[] buf, int rowOff, int x, int bitDepth) => bitDepth switch
    {
        8 => buf[rowOff + x],
        4 => (buf[rowOff + (x >> 1)] >> ((1 - (x & 1)) * 4)) & 0x0F,
        2 => (buf[rowOff + (x >> 2)] >> ((3 - (x & 3)) * 2)) & 0x03,
        1 => (buf[rowOff + (x >> 3)] >> (7 - (x & 7))) & 0x01,
        _ => 0,
    };

    static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    static void BlendOver(ref byte dr, ref byte dg, ref byte db, ref byte da, byte sr, byte sg, byte sb, byte sa)
    {
        if (sa == 0) return;
        if (sa == 255 || da == 0)
        {
            dr = sr; dg = sg; db = sb; da = sa;
            return;
        }
        float saF = sa / 255f;
        float daF = da / 255f;
        float outA = saF + daF * (1f - saF);
        float inv = 1f / outA;
        dr = (byte)Math.Clamp((int)MathF.Round((sr * saF + dr * daF * (1f - saF)) * inv), 0, 255);
        dg = (byte)Math.Clamp((int)MathF.Round((sg * saF + dg * daF * (1f - saF)) * inv), 0, 255);
        db = (byte)Math.Clamp((int)MathF.Round((sb * saF + db * daF * (1f - saF)) * inv), 0, 255);
        da = (byte)Math.Clamp((int)MathF.Round(outA * 255f), 0, 255);
    }

    static byte[] EncodeRgbaPng(int w, int h, byte[] filteredRaw)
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
