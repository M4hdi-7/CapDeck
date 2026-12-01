using System.Text;

namespace CapDeck;

/// <summary>
/// Small QR code encoder for the pairing link: byte mode, error correction level L, versions 1-5
/// (up to 106 bytes, plenty for a URL). Follows the ISO 18004 layout; no external library.
/// </summary>
static class Qr
{
    // Data codewords and error-correction codewords for versions 1-5 at level L (one block each).
    static readonly int[] DataCodewords = [0, 19, 34, 55, 80, 108];
    static readonly int[] EccCodewords = [0, 7, 10, 15, 20, 26];

    /// <summary>The QR modules (true = dark), or null if the text is too long.</summary>
    public static bool[,]? Encode(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        int version = 0;
        for (int v = 1; v <= 5; v++)
            if (4 + 8 + bytes.Length * 8 <= DataCodewords[v] * 8) { version = v; break; }
        if (version == 0) return null;

        var data = Codewords(bytes, DataCodewords[version]);
        var all = data.Concat(ReedSolomon(data, EccCodewords[version])).ToArray();

        int size = 17 + 4 * version;
        bool[,]? best = null;
        int bestPenalty = int.MaxValue;
        for (int mask = 0; mask < 8; mask++)
        {
            var (m, isFunction) = FunctionPatterns(version, size);
            PlaceData(m, isFunction, all, size);
            ApplyMask(m, isFunction, mask, size);
            DrawFormat(m, isFunction, mask, size);
            int p = Penalty(m, size);
            if (p < bestPenalty) { bestPenalty = p; best = m; }
        }
        return best;
    }

    /// <summary>The code as an SVG with a 4-module quiet zone.</summary>
    public static string? Svg(string text, int pixels = 280)
    {
        var m = Encode(text);
        if (m == null) return null;
        int size = m.GetLength(0), total = size + 8;
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {total} {total}\" width=\"{pixels}\" height=\"{pixels}\" shape-rendering=\"crispEdges\">");
        sb.Append($"<rect width=\"{total}\" height=\"{total}\" fill=\"#fff\"/><path fill=\"#111\" d=\"");
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (m[y, x]) sb.Append($"M{x + 4} {y + 4}h1v1h-1z");
        sb.Append("\"/></svg>");
        return sb.ToString();
    }

    static byte[] Codewords(byte[] bytes, int capacity)
    {
        var bits = new List<bool>();
        void Put(int value, int count) { for (int i = count - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0); }
        Put(0b0100, 4);         // byte mode
        Put(bytes.Length, 8);   // character count (versions 1-9)
        foreach (var b in bytes) Put(b, 8);
        int max = capacity * 8;
        Put(0, Math.Min(4, max - bits.Count)); // terminator
        while (bits.Count % 8 != 0) bits.Add(false);
        var result = new List<byte>();
        for (int i = 0; i < bits.Count; i += 8)
        {
            int b = 0;
            for (int j = 0; j < 8; j++) b = (b << 1) | (bits[i + j] ? 1 : 0);
            result.Add((byte)b);
        }
        for (bool alt = true; result.Count < capacity; alt = !alt) result.Add(alt ? (byte)0xEC : (byte)0x11);
        return result.ToArray();
    }

    // ---- Reed-Solomon over GF(256), polynomial 0x11D ----

    static byte Mul(int x, int y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--)
        {
            z = (z << 1) ^ ((z >> 7) * 0x11D);
            z ^= ((y >> i) & 1) * x;
        }
        return (byte)z;
    }

    static byte[] ReedSolomon(byte[] data, int degree)
    {
        var divisor = new byte[degree];
        divisor[degree - 1] = 1;
        int root = 1;
        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < degree; j++)
            {
                divisor[j] = Mul(divisor[j], root);
                if (j + 1 < degree) divisor[j] ^= divisor[j + 1];
            }
            root = Mul(root, 0x02);
        }
        var result = new byte[degree];
        foreach (var b in data)
        {
            int factor = b ^ result[0];
            Array.Copy(result, 1, result, 0, degree - 1);
            result[degree - 1] = 0;
            for (int i = 0; i < degree; i++) result[i] ^= Mul(divisor[i], factor);
        }
        return result;
    }

    // ---- layout ----

    static (bool[,] m, bool[,] isFunction) FunctionPatterns(int version, int size)
    {
        var m = new bool[size, size];
        var f = new bool[size, size];
        void Set(int x, int y, bool dark) { m[y, x] = dark; f[y, x] = true; }

        for (int i = 0; i < size; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); } // timing

        foreach (var (cx, cy) in new[] { (3, 3), (size - 4, 3), (3, size - 4) }) // finders + separators
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    int d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    Set(x, y, d != 2 && d != 4);
                }

        if (version >= 2) // one alignment pattern for versions 2-6
        {
            int p = size - 7;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    Set(p + dx, p + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
        }

        DrawFormat(m, f, 0, size); // reserve the format areas; real bits are drawn after masking
        return (m, f);
    }

    static void PlaceData(bool[,] m, bool[,] f, byte[] data, int size)
    {
        int i = 0;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5; // skip the vertical timing column
            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int y = upward ? size - 1 - vert : vert;
                    if (f[y, x] || i >= data.Length * 8) continue;
                    m[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                    i++;
                }
            }
        }
    }

    static void ApplyMask(bool[,] m, bool[,] f, int mask, int size)
    {
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (f[y, x]) continue;
                bool invert = mask switch
                {
                    0 => (x + y) % 2 == 0,
                    1 => y % 2 == 0,
                    2 => x % 3 == 0,
                    3 => (x + y) % 3 == 0,
                    4 => (x / 3 + y / 2) % 2 == 0,
                    5 => x * y % 2 + x * y % 3 == 0,
                    6 => (x * y % 2 + x * y % 3) % 2 == 0,
                    _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                };
                if (invert) m[y, x] = !m[y, x];
            }
    }

    static void DrawFormat(bool[,] m, bool[,] f, int mask, int size)
    {
        int data = (1 << 3) | mask; // level L = 01
        int rem = data;
        for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
        int bits = ((data << 10) | rem) ^ 0x5412;
        bool Bit(int i) => ((bits >> i) & 1) != 0;
        void Set(int x, int y, bool dark) { m[y, x] = dark; f[y, x] = true; }

        for (int i = 0; i <= 5; i++) Set(8, i, Bit(i));
        Set(8, 7, Bit(6));
        Set(8, 8, Bit(7));
        Set(7, 8, Bit(8));
        for (int i = 9; i < 15; i++) Set(14 - i, 8, Bit(i));
        for (int i = 0; i < 8; i++) Set(size - 1 - i, 8, Bit(i));
        for (int i = 8; i < 15; i++) Set(8, size - 15 + i, Bit(i));
        Set(8, size - 8, true); // the always-dark module
    }

    /// <summary>Standard mask penalty: long runs, 2x2 blocks, finder-like patterns, and dark/light balance.</summary>
    static int Penalty(bool[,] m, int size)
    {
        int score = 0;
        for (int pass = 0; pass < 2; pass++)
            for (int a = 0; a < size; a++)
            {
                int run = 1;
                for (int b = 1; b < size; b++)
                {
                    bool cur = pass == 0 ? m[a, b] : m[b, a], prev = pass == 0 ? m[a, b - 1] : m[b - 1, a];
                    if (cur == prev) { run++; if (run == 5) score += 3; else if (run > 5) score++; }
                    else run = 1;
                }
                for (int b = 0; b + 6 < size; b++) // 1:1:3:1:1 finder-like
                {
                    bool M(int k) => pass == 0 ? m[a, b + k] : m[b + k, a];
                    if (M(0) && !M(1) && M(2) && M(3) && M(4) && !M(5) && M(6)) score += 40;
                }
            }
        for (int y = 0; y + 1 < size; y++)
            for (int x = 0; x + 1 < size; x++)
                if (m[y, x] == m[y, x + 1] && m[y, x] == m[y + 1, x] && m[y, x] == m[y + 1, x + 1]) score += 3;
        int dark = 0;
        foreach (var v in m) if (v) dark++;
        int total = size * size;
        score += Math.Abs(dark * 20 - total * 10) / total * 10;
        return score;
    }
}
