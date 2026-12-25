// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace L3Debloat;

/// <summary>Contrast and white tone. The screen has no such settings, so pictures are changed before they are sent.</summary>
public static class ScreenColor
{
    /// <param name="bitmap">Changed in place; transparency is kept.</param>
    /// <param name="contrast">Percent; 100 leaves it as it is.</param>
    /// <param name="tone">-100 (cool) to 100 (warm); 0 leaves it as it is.</param>
    public static void Apply(Bitmap bitmap, int contrast, int tone)
    {
        if (contrast == 100 && tone == 0) return;
        double warm = Math.Max(tone, 0) / 100.0, cool = Math.Max(-tone, 0) / 100.0;
        byte[] red = Curve(contrast, 1 - 0.35 * cool), green = Curve(contrast, 1 - 0.18 * warm - 0.10 * cool), blue = Curve(contrast, 1 - 0.50 * warm);

        var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var pixels = new byte[data.Stride * data.Height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = blue[pixels[i]];
            pixels[i + 1] = green[pixels[i + 1]];
            pixels[i + 2] = red[pixels[i + 2]];
        }
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
    }

    // The tone comes after the contrast's limit, so that pure white is tinted too.
    static byte[] Curve(int contrast, double strength) =>
        [.. Enumerable.Range(0, 256).Select(v => (byte)Math.Round(Math.Clamp((v - 128) * contrast / 100.0 + 128, 0, 255) * strength))];
}
