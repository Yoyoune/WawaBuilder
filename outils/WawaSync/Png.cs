using System.IO.Compression;

namespace WawaSync;

/// <summary>Minimal deterministic PNG writer (RGBA 8 bits, adaptive row filters, zlib).</summary>
public static class Png
{
    static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(byte[] rgba, int w, int h)
    {
        int stride = w * 4;
        var filtered = new byte[(stride + 1) * h];
        var candidate = new byte[stride];
        var best = new byte[stride];
        for (int y = 0; y < h; y++)
        {
            int row = y * stride, prev = (y - 1) * stride;
            long bestScore = long.MaxValue; byte bestType = 0;
            for (byte type = 0; type <= 4; type++)
            {
                long score = 0;
                for (int x = 0; x < stride; x++)
                {
                    int a = x >= 4 ? rgba[row + x - 4] : 0;
                    int b = y > 0 ? rgba[prev + x] : 0;
                    int c = x >= 4 && y > 0 ? rgba[prev + x - 4] : 0;
                    int raw = rgba[row + x];
                    int v = type switch
                    {
                        0 => raw,
                        1 => raw - a,
                        2 => raw - b,
                        3 => raw - ((a + b) >> 1),
                        _ => raw - Paeth(a, b, c),
                    };
                    candidate[x] = (byte)v;
                    int signe = (sbyte)(byte)v;
                    score += signe < 0 ? -signe : signe;
                }
                if (score < bestScore) { bestScore = score; bestType = type; Buffer.BlockCopy(candidate, 0, best, 0, stride); }
            }
            filtered[y * (stride + 1)] = bestType;
            Buffer.BlockCopy(best, 0, filtered, y * (stride + 1) + 1, stride);
        }

        byte[] idat;
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, true)) z.Write(filtered, 0, filtered.Length);
            idat = ms.ToArray();
        }

        using var png = new MemoryStream();
        png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        var ihdr = new byte[13];
        WriteBE(ihdr, 0, (uint)w); WriteBE(ihdr, 4, (uint)h);
        ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        Chunk(png, "IHDR", ihdr);
        Chunk(png, "IDAT", idat);
        Chunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    /// <summary>Reads an 8-bit RGB / RGBA PNG without interlacing (the lineage pictures); null for any other kind.</summary>
    public static (byte[] rgba, int w, int h)? Decode(byte[] f)
    {
        static int BE(byte[] b, int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
        if (f.Length < 33 || f[1] != 'P' || f[2] != 'N' || f[3] != 'G') return null;
        int w = BE(f, 16), h = BE(f, 20), couleur = f[25];
        if (f[24] != 8 || (couleur != 2 && couleur != 6) || f[28] != 0) return null;
        using var idat = new MemoryStream();
        for (int p = 8; p + 12 <= f.Length;)
        {
            int n = BE(f, p);
            if (f[p + 4] == 'I' && f[p + 5] == 'D') idat.Write(f, p + 8, n);
            p += n + 12;
        }
        idat.Position = 0;
        int bpp = couleur == 6 ? 4 : 3, pas = w * bpp;
        var brut = new byte[(pas + 1) * h];
        using (var z = new ZLibStream(idat, CompressionMode.Decompress)) z.ReadExactly(brut);
        var px = new byte[pas * h]; var rgba = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int type = brut[y * (pas + 1)];
            for (int x = 0; x < pas; x++)
            {
                int a = x >= bpp ? px[y * pas + x - bpp] : 0, b = y > 0 ? px[(y - 1) * pas + x] : 0, c = x >= bpp && y > 0 ? px[(y - 1) * pas + x - bpp] : 0;
                px[y * pas + x] = (byte)(brut[y * (pas + 1) + 1 + x] + type switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) >> 1, _ => Paeth(a, b, c) });
            }
            for (int x = 0; x < w; x++)
            {
                int s = y * pas + x * bpp, d = (y * w + x) * 4;
                rgba[d] = px[s]; rgba[d + 1] = px[s + 1]; rgba[d + 2] = px[s + 2]; rgba[d + 3] = bpp == 4 ? px[s + 3] : (byte)255;
            }
        }
        return (rgba, w, h);
    }

    /// <summary>Shrinks to <paramref name="max"/> pixels at most (average of the covered pixels, weighted by their opacity).</summary>
    public static byte[] Shrink(byte[] png, int max)
    {
        if (Decode(png) is not var (px, w, h) || Math.Max(w, h) <= max) return png;
        double k = (double)Math.Max(w, h) / max;
        int l = Math.Max(1, (int)Math.Round(w / k)), m = Math.Max(1, (int)Math.Round(h / k));
        var r = new byte[l * m * 4];
        for (int y = 0; y < m; y++)
            for (int x = 0; x < l; x++)
            {
                double x0 = (double)x * w / l, x1 = (double)(x + 1) * w / l, y0 = (double)y * h / m, y1 = (double)(y + 1) * h / m, sr = 0, sv = 0, sb = 0, sa = 0, st = 0;
                for (int j = (int)y0; j < Math.Min(h, Math.Ceiling(y1)); j++)
                    for (int i = (int)x0; i < Math.Min(w, Math.Ceiling(x1)); i++)
                    {
                        double part = (Math.Min(x1, i + 1) - Math.Max(x0, i)) * (Math.Min(y1, j + 1) - Math.Max(y0, j));
                        int s = (j * w + i) * 4; double a = part * px[s + 3];
                        sr += px[s] * a; sv += px[s + 1] * a; sb += px[s + 2] * a; sa += a; st += part;
                    }
                int d = (y * l + x) * 4;
                if (sa > 0) { r[d] = (byte)Math.Round(sr / sa); r[d + 1] = (byte)Math.Round(sv / sa); r[d + 2] = (byte)Math.Round(sb / sa); }
                r[d + 3] = (byte)Math.Round(sa / st);
            }
        return Encode(r, l, m);
    }

    static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; WriteBE(len, 0, (uint)data.Length); s.Write(len);
        var t = System.Text.Encoding.ASCII.GetBytes(type); s.Write(t); s.Write(data);
        uint crc = 0xFFFFFFFF;
        foreach (var b in t) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        var c = new byte[4]; WriteBE(c, 0, crc ^ 0xFFFFFFFF); s.Write(c);
    }

    static void WriteBE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }
}
