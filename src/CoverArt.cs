using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CapDeck;

/// <summary>
/// Spotify hands Windows a 300x300 thumbnail with black bars around the real cover (or a frame of the video, while a music video plays).
/// This trims uniform black borders, crops to a centred square and re-encodes it as a JPEG of at most 1200 x 1200.
/// </summary>
static class CoverArt
{
    const int OutputSize = 1200;     // the Full art player shows it about 400pt tall, so 1200px on a 3x screen
    const int SmallSize = 240;       // the dock and the keycap card show it at 62pt or less
    const int DarkLevel = 20;        // a pixel this dark (every channel) counts as border
    const double DarkShare = 0.97;   // a row or column this dark counts as border
    const double MaxTrim = 0.25;     // never trim more than a quarter from a side
    const double VideoShape = 1.3;   // wider than this (after trimming bars) is a frame of a video, not a cover

    /// <param name="trimBorders">False for covers from a real album source, which never come with padding bars.</param>
    public static async Task<byte[]?> Clean(byte[] input, bool trimBorders = true) => (await Process(input, trimBorders)).Data;

    /// <summary>
    /// A player's own picture, cleaned up, and whether it looks like a frame of a music video: a wide picture, often
    /// letterboxed into a square. A cover is square.
    /// </summary>
    public static Task<(byte[]? Data, bool VideoFrame)> Thumbnail(byte[] input) => Process(input, trimBorders: true);

    static async Task<(byte[]? Data, bool VideoFrame)> Process(byte[] input, bool trimBorders)
    {
        try
        {
            using var src = new MemoryStream(input, writable: false).AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(src);
            int w = (int)decoder.PixelWidth, h = (int)decoder.PixelHeight;
            if (w < 16 || h < 16) return (null, false);

            var data = await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform(),
                ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);
            var px = data.DetachPixelData();

            int left = 0, right = 0, top = 0, bottom = 0;
            if (trimBorders)
            {
                while (left < w * MaxTrim && DarkColumn(px, w, h, left)) left++;
                while (right < w * MaxTrim && DarkColumn(px, w, h, w - 1 - right)) right++;
                while (top < h * MaxTrim && DarkRow(px, w, top)) top++;
                while (bottom < h * MaxTrim && DarkRow(px, w, h - 1 - bottom)) bottom++;
            }

            // Trim the same amount from opposite sides. Letterbox and pillarbox bars are symmetric;
            // a genuinely dark cover with its subject off-centre is left alone.
            int trimX = Math.Min(left, right), trimY = Math.Min(top, bottom);
            if (trimX > 0 || trimY > 0) Log.Write($"Cover {w}x{h}: trimmed {trimX}px from left and right, {trimY}px from top and bottom");
            int cw = w - 2 * trimX, ch = h - 2 * trimY;
            bool video = cw >= ch * VideoShape;

            // Centred square.
            int side = Math.Min(cw, ch);
            int x0 = trimX + (cw - side) / 2, y0 = trimY + (ch - side) / 2;

            var square = new byte[side * side * 4];
            for (int y = 0; y < side; y++)
                System.Buffer.BlockCopy(px, ((y0 + y) * w + x0) * 4, square, y * side * 4, side * 4);

            return (await Jpeg(square, side, side, Math.Min(side, OutputSize)), video);
        }
        catch (Exception ex)
        {
            Log.Write("Cover clean-up failed, sending it as-is: " + ex.Message);
            return (null, false);
        }
    }

    /// <summary>A small copy of a cover, for the dock and the keycap card, so the phone doesn't decode a large picture there.</summary>
    public static async Task<byte[]?> Small(byte[] input)
    {
        try
        {
            using var src = new MemoryStream(input, writable: false).AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(src);
            int w = (int)decoder.PixelWidth, h = (int)decoder.PixelHeight;
            if (w <= SmallSize && h <= SmallSize) return input;
            var data = await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform(),
                ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);
            int side = Math.Min(w, h);
            double k = (double)SmallSize / side;
            return await Jpeg(data.DetachPixelData(), w, h, SmallSize, (int)Math.Round(w * k), (int)Math.Round(h * k));
        }
        catch (Exception ex)
        {
            Log.Write("Small cover failed: " + ex.Message);
            return null;
        }
    }

    static Task<byte[]> Jpeg(byte[] px, int w, int h, int size) => Jpeg(px, w, h, size, size, size);

    static async Task<byte[]> Jpeg(byte[] px, int w, int h, int size, int outW, int outH)
    {
        using var dst = new InMemoryRandomAccessStream();
        var quality = new BitmapPropertySet { { "ImageQuality", new BitmapTypedValue(0.9f, global::Windows.Foundation.PropertyType.Single) } };
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, dst, quality);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)w, (uint)h, 96, 96, px);
        if (outW != w || outH != h)
        {
            encoder.BitmapTransform.ScaledWidth = (uint)outW;
            encoder.BitmapTransform.ScaledHeight = (uint)outH;
            encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
        }
        await encoder.FlushAsync();
        dst.Seek(0);
        using var ms = new MemoryStream((int)dst.Size);
        using (var r = dst.AsStreamForRead()) await r.CopyToAsync(ms);
        return ms.ToArray();
    }

    static bool Dark(byte[] px, int i) => px[i] < DarkLevel && px[i + 1] < DarkLevel && px[i + 2] < DarkLevel;

    static bool DarkRow(byte[] px, int w, int y)
    {
        int dark = 0;
        for (int x = 0; x < w; x++) if (Dark(px, (y * w + x) * 4)) dark++;
        return dark >= w * DarkShare;
    }

    static bool DarkColumn(byte[] px, int w, int h, int x)
    {
        int dark = 0;
        for (int y = 0; y < h; y++) if (Dark(px, (y * w + x) * 4)) dark++;
        return dark >= h * DarkShare;
    }
}
