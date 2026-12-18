using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace CapDeck;

/// <summary>Pulls real app icons from Windows (works for normal exes and Store apps) and caches them as PNGs.</summary>
static class Icons
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx, cy; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr bindCtx, [In] ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

    const int SIIGBF_BIGGERSIZEOK = 0x1, SIIGBF_ICONONLY = 0x4;

    public static void Prepare(Deck deck)
    {
        Directory.CreateDirectory(Paths.IconCache);
        var todo = new List<(Button b, string source, string file)>();
        foreach (var b in deck.AllButtons)
        {
            if (b.Image != null)
            {
                // The user's own picture beats the app's icon; a missing file falls back to the usual icon.
                if (File.Exists(Path.Combine(Paths.IconCache, b.Image.File))) { b.IconUrl = "/icons/" + b.Image.File; continue; }
                b.Image = null;
            }
            if (b.Action.Type != "app" || !(b.Icon is null or "app")) continue;
            string? source = b.Action.Aumid != null
                ? @"shell:AppsFolder\" + b.Action.Aumid
                : b.Action.Path != null ? Environment.ExpandEnvironmentVariables(b.Action.Path) : null;
            if (source == null) continue;

            string hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(source.ToLowerInvariant())))[..12].ToLowerInvariant();
            string file = Path.Combine(Paths.IconCache, hash + ".png");
            b.IconUrl = "/icons/" + hash + ".png";
            if (!File.Exists(file)) todo.Add((b, source, file));
        }
        if (todo.Count == 0) return;

        // Shell imaging wants an STA thread.
        var t = new Thread(() =>
        {
            foreach (var (b, source, file) in todo)
            {
                try
                {
                    var png = Extract(source, 96);
                    if (png != null) File.WriteAllBytes(file, png);
                    else b.IconUrl = null;
                }
                catch (Exception ex)
                {
                    Log.Write($"Icon for '{b.Label}' failed: {ex.Message}");
                    b.IconUrl = null;
                }
            }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
    }

    /// <summary>
    /// Icon for an app by path or Store app ID (for the editor's app list). Cached on disk like the deck's icons.
    /// </summary>
    public static byte[]? ForSource(string source) => ForSourceHashed(source).png;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string?> PlayerIcons = new();

    /// <summary>URL of the icon for the app behind a media session (Spotify, Brave...), or null if it has none.
    /// Looked up once per app, then served from the icon cache like the deck's own icons.</summary>
    public static string? UrlForPlayer(string aumid) =>
        string.IsNullOrEmpty(aumid) ? null : PlayerIcons.GetOrAdd(aumid, a =>
        {
            var (png, hash) = ForSourceHashed(a);
            return png == null ? null : "/icons/" + hash + ".png";
        });

    static (byte[]? png, string hash) ForSourceHashed(string source)
    {
        source = Environment.ExpandEnvironmentVariables(source); // deck paths may use %LOCALAPPDATA% and friends
        if (!source.Contains('\\') && !source.Contains('!') && !source.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            source = @"shell:AppsFolder\" + source; // a bare app ID like "Chrome"
        else if (source.Contains('!') && !source.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            source = @"shell:AppsFolder\" + source; // a Store app ID
        string hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(source.ToLowerInvariant())))[..12].ToLowerInvariant();
        string file = Path.Combine(Paths.IconCache, hash + ".png");
        if (File.Exists(file)) return (File.ReadAllBytes(file), hash);

        byte[]? png = null;
        var t = new Thread(() => { try { png = Extract(source, 96); } catch { } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (png == null) return (null, hash);
        Directory.CreateDirectory(Paths.IconCache);
        try { File.WriteAllBytes(file, png); } catch { }
        return (png, hash);
    }

    static byte[]? Extract(string source, int size)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        SHCreateItemFromParsingName(source, IntPtr.Zero, ref iid, out var factory);
        try
        {
            if (factory.GetImage(new SIZE { cx = size, cy = size }, SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK, out var hbm) != 0 || hbm == IntPtr.Zero)
                return null;
            try { return HBitmapToPng(hbm); }
            finally { Native.DeleteObject(hbm); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    static byte[]? HBitmapToPng(IntPtr hbm)
    {
        if (Native.GetObject(hbm, Marshal.SizeOf<Native.BITMAP>(), out var bm) == 0) return null;
        int w = bm.bmWidth, h = Math.Abs(bm.bmHeight);
        var bi = new Native.BITMAPINFOHEADER
        {
            biSize = (uint)Marshal.SizeOf<Native.BITMAPINFOHEADER>(),
            biWidth = w,
            biHeight = -h, // top-down rows
            biPlanes = 1,
            biBitCount = 32,
        };
        var px = new byte[w * h * 4];
        var dc = Native.GetDC(IntPtr.Zero);
        try
        {
            if (Native.GetDIBits(dc, hbm, 0, (uint)h, px, ref bi, 0) == 0) return null;
        }
        finally { Native.ReleaseDC(IntPtr.Zero, dc); }

        bool hasAlpha = false;
        for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { hasAlpha = true; break; }

        // BGRA (premultiplied) -> RGBA (straight)
        for (int i = 0; i < px.Length; i += 4)
        {
            byte b = px[i], g = px[i + 1], r = px[i + 2], a = hasAlpha ? px[i + 3] : (byte)255;
            if (a is > 0 and < 255)
            {
                r = (byte)Math.Min(255, r * 255 / a);
                g = (byte)Math.Min(255, g * 255 / a);
                b = (byte)Math.Min(255, b * 255 / a);
            }
            px[i] = r; px[i + 1] = g; px[i + 2] = b; px[i + 3] = a;
        }
        return Png.Encode(w, h, px);
    }
}

/// <summary>Minimal PNG writer (RGBA, no filtering). Enough for icons; avoids pulling in an imaging library.</summary>
static class Png
{
    static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(int w, int h, byte[] rgba)
    {
        using var ms = new MemoryStream();
        ms.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), w);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), h);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        WriteChunk(ms, "IHDR", ihdr);

        using var raw = new MemoryStream();
        using (var z = new ZLibStream(raw, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (int y = 0; y < h; y++)
            {
                z.WriteByte(0); // filter: none
                z.Write(rgba, y * w * 4, w * 4);
            }
        }
        WriteChunk(ms, "IDAT", raw.ToArray());
        WriteChunk(ms, "IEND", []);
        return ms.ToArray();
    }

    static void WriteChunk(Stream s, string type, byte[] data)
    {
        var head = new byte[8];
        BinaryPrimitives.WriteInt32BigEndian(head, data.Length);
        for (int i = 0; i < 4; i++) head[4 + i] = (byte)type[i];
        s.Write(head);
        s.Write(data);
        uint crc = Crc(0xFFFFFFFF, head.AsSpan(4, 4));
        crc = Crc(crc, data) ^ 0xFFFFFFFF;
        var tail = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(tail, crc);
        s.Write(tail);
    }

    static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }
}

/// <summary>CapDeck's own icon, drawn in code: an orange keycap with a 2x2 key grid. Used for the tray and the phone's home screen.</summary>
static class AppIcon
{
    static byte[]? _touch, _favicon;
    public static byte[] TouchPng => _touch ??= Png.Encode(180, 180, Render(180, fullBleed: true));
    public static byte[] FaviconPng => _favicon ??= Png.Encode(64, 64, Render(64, fullBleed: false));

    public static IntPtr CreateTrayIcon()
    {
        int n = Native.GetSystemMetrics(Native.SM_CXSMICON);
        if (n <= 0) n = 16;
        var png = Png.Encode(n, n, Render(n, fullBleed: false));
        return Native.CreateIconFromResourceEx(png, (uint)png.Length, true, 0x00030000, n, n, 0);
    }

    static byte[] Render(int n, bool fullBleed)
    {
        var px = new byte[n * n * 4];
        float s = n / 32f;
        float half = n / 2f;
        (float cx, float cy, bool dark)[] keys = [(11, 11, false), (21, 11, true), (11, 21, false), (21, 21, false)];

        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float fx = x + .5f, fy = y + .5f;
            float baseA = fullBleed ? 1f : Coverage(RoundRect(fx, fy, half, half, half - .5f * s, half - .5f * s, 7.5f * s));
            float t = fy / n;
            float r = Lerp(255, 236, t), g = Lerp(156, 112, t), b = Lerp(64, 10, t);

            foreach (var k in keys)
            {
                float ka = Coverage(RoundRect(fx, fy, k.cx * s, k.cy * s, 3.9f * s, 3.9f * s, 1.6f * s));
                if (ka <= 0) continue;
                float kr = k.dark ? 47 : 250, kg = k.dark ? 47 : 249, kb = k.dark ? 51 : 245;
                r = Lerp(r, kr, ka); g = Lerp(g, kg, ka); b = Lerp(b, kb, ka);
            }
            int i = (y * n + x) * 4;
            px[i] = (byte)r; px[i + 1] = (byte)g; px[i + 2] = (byte)b; px[i + 3] = (byte)(baseA * 255);
        }
        return px;
    }

    static float RoundRect(float px, float py, float cx, float cy, float hw, float hh, float r)
    {
        float qx = Math.Abs(px - cx) - hw + r, qy = Math.Abs(py - cy) - hh + r;
        float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
    }

    static float Coverage(float d) => Math.Clamp(.5f - d, 0, 1);
    static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
