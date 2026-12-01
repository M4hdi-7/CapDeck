using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CapDeck;

/// <summary>
/// Spotify hands Windows a 300x300 thumbnail with black bars around the real cover.
/// This trims uniform black borders, crops to a centred square and re-encodes a small JPEG.
/// </summary>
static class CoverArt
{
    const int OutputSize = 240;      // the phone shows it at 62pt, so 124px on a 2x screen; 240 leaves headroom
    const int DarkLevel = 20;        // a pixel this dark (every channel) counts as border
    const double DarkShare = 0.97;   // a row or column this dark counts as border
    const double MaxTrim = 0.25;     // never trim more than a quarter from a side

    /// <param name="trimBorders">False for covers from a real album source, which never come with padding bars.</param>
    public static async Task<byte[]?> Clean(byte[] input, bool trimBorders = true)
    {
        try
        {
            using var src = new MemoryStream(input, writable: false).AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(src);
            int w = (int)decoder.PixelWidth, h = (int)decoder.PixelHeight;
            if (w < 16 || h < 16) return null;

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

            // Centred square.
            int side = Math.Min(cw, ch);
            int x0 = trimX + (cw - side) / 2, y0 = trimY + (ch - side) / 2;

            var square = new byte[side * side * 4];
            for (int y = 0; y < side; y++)
                System.Buffer.BlockCopy(px, ((y0 + y) * w + x0) * 4, square, y * side * 4, side * 4);

            using var dst = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, dst);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)side, (uint)side, 96, 96, square);
            if (side > OutputSize)
            {
                encoder.BitmapTransform.ScaledWidth = OutputSize;
                encoder.BitmapTransform.ScaledHeight = OutputSize;
                encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
            }
            await encoder.FlushAsync();

            dst.Seek(0);
            using var ms = new MemoryStream((int)dst.Size);
            using (var r = dst.AsStreamForRead()) await r.CopyToAsync(ms);
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            Log.Write("Cover clean-up failed, sending it as-is: " + ex.Message);
            return null;
        }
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
