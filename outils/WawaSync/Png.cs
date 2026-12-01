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
