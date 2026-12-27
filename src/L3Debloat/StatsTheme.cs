// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

namespace L3Debloat;

/// <summary>
/// L-Connect's black and white stats theme (88006): its background picture, with the numbers drawn here.
/// The dark version is the same theme with its colours inverted. The detailed version keeps the three squares and puts six cards in each.
/// In the detailed version, each square's title plate and the line along its left and bottom get the component's colour, and
/// the temperatures and usages change colour like a stop light; everything else stays black and white.
/// </summary>
public static class StatsTheme
{
    const int Width = 1920, Height = 480;
    // The theme's own font belongs to L-Connect. Agency FB comes with Office; Bahnschrift comes with Windows.
    // Both are scaled to the size of the theme's font, so three digits still fit the small cards.
    static readonly (string Name, float ScaleX, float ScaleY) Typeface =
        FontFamily.Families.Any(f => f.Name == "Agency FB") ? ("Agency FB", 0.82f, 0.915f) : ("Bahnschrift Condensed", 0.8f, 0.95f);

    public static string BackgroundPath(bool light) =>
        Path.Combine(AppContext.BaseDirectory, "themes", light ? "88006" : "88006-inverted", "background.png");

    // The detailed version's cards: two columns, each filled from the top down.
    const int CardTop = 96, CardHeight = 112, CardStep = 124, ColumnGap = 14, NumberHeight = 84;
    static readonly (int Left, int Right)[] Squares = [(41, 663), (710, 1218), (1266, 1888)];

    static Rectangle Card(int square, int index)
    {
        var (left, right) = Squares[square];
        int width = (right - left - ColumnGap) / 2;
        return new Rectangle(left + index / 3 * (width + ColumnGap), CardTop + index % 3 * CardStep, width, CardHeight);
    }

    // The three squares' panels in the picture, and each component's colour in the detailed version: CPU red, GPU green, RAM purple.
    const int PanelBottom = 465;
    static readonly (int Left, int Right, Color Accent)[] Panels =
        [(24, 679, Color.FromArgb(235, 45, 45)), (695, 1229, Color.FromArgb(46, 204, 64)), (1248, 1903, Color.FromArgb(165, 95, 240))];

    // Where a temperature (°C) or usage (%) turns yellow and red, for CPU, GPU and RAM.
    // Red is close to the limit: 90 °C for a Ryzen 9 5900XT, 88 °C for an RTX 5080. RAM may reach 85 °C, but overclocked memory has less margin.
    // GPU usage never turns red: a game normally uses all of it, and red has to stay rare to be noticed.
    static readonly (int Yellow, int Red)[] TempLevels = [(70, 85), (70, 80), (50, 60)], UsageLevels = [(50, 85), (50, int.MaxValue), (70, 90)];

    /// <summary>The stop light colour for the number as it is shown, or null for a card without one, a missing reading or an idle GPU.</summary>
    static Color? StopLight(int square, string label, double? value, bool light)
    {
        var levels = label switch { "TEMP" => TempLevels, "USAGE" => UsageLevels, _ => null };
        if (levels == null || value == null) return null;
        double shown = Math.Round(value.Value, MidpointRounding.AwayFromZero);
        if (square == 1 && label == "USAGE" && shown < 1) return null; // an idle GPU is often at 0%
        // Darker on the light version, to stay readable on white.
        if (shown >= levels[square].Red) return light ? Color.FromArgb(205, 20, 20) : Color.FromArgb(255, 45, 45);
        if (shown >= levels[square].Yellow) return light ? Color.FromArgb(200, 115, 0) : Color.FromArgb(255, 205, 0);
        return light ? Color.FromArgb(0, 125, 45) : Color.FromArgb(60, 220, 90);
    }

    /// <summary>Colours each square's title plate and the line along its left and bottom, which the picture has in white (or black).</summary>
    static void Tint(Bitmap bitmap, bool light)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var pixels = new byte[data.Stride * Height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        for (int k = 0; k < Panels.Length; k++)
        {
            var (left, right, accent) = Panels[k];
            int end = k + 1 < Panels.Length ? Panels[k + 1].Left - 8 : Width;
            for (int y = 0; y < Height; y++)
                for (int x = left - 8; x < end; x++)
                {
                    int i = y * data.Stride + x * 4, dx = x - left, dy = PanelBottom - y;
                    // The dark version's greys: field 98, line 198, panel 0, plate 255, the plate's shadow 162. The light version has their opposites.
                    int grey = light ? 255 - pixels[i] : pixels[i], from;
                    float share;
                    if (dx < 0 || dy < 0) (share, from) = ((grey - 98) / 100f, 98);   // the line, fading into the field
                    else if (dx + dy <= 7) (share, from) = (grey / 198f, 0);         // the panel's round corner, where it meets the line
                    else if (y is >= 26 and <= 90 && dx >= 6 && x <= right - 6) (share, from) = (grey / 255f, 0); // the title plate and its shadow
                    else continue;
                    if (share <= 0) continue;
                    share = Math.Min(share, 1);
                    if (light) from = 255 - from;
                    pixels[i] = (byte)MathF.Round(from + (accent.B - from) * share);
                    pixels[i + 1] = (byte)MathF.Round(from + (accent.G - from) * share);
                    pixels[i + 2] = (byte)MathF.Round(from + (accent.R - from) * share);
                }
        }
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
    }

    public static Bitmap Background(Content content, bool light)
    {
        // Lian Li's picture isn't part of the public download; without it the app draws its own.
        if (!File.Exists(BackgroundPath(light))) return DrawnBackground(content, light);
        using var file = Image.FromFile(BackgroundPath(light));
        var bitmap = new Bitmap(file);
        if (content != Content.StatsDetailed) return bitmap;
        Tint(bitmap, light);

        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var card = new SolidBrush(bitmap.GetPixel(470, 440));
        using var shadow = new SolidBrush(Gray(84, light));
        for (int square = 0; square < 3; square++)
        {
            var (left, right) = Squares[square];
            g.FillRectangle(light ? Brushes.White : Brushes.Black, left - 12, 86, right - left + 22, 377); // the theme's own cards
            for (int i = 0; i < 6; i++)
            {
                var area = Card(square, i);
                FillRounded(g, shadow, area with { X = area.X - 5, Y = area.Y + 6 });
                FillRounded(g, card, area);
            }
        }
        return bitmap;
    }

    /// <summary>The app's own flat background: three squares with a title plate, and the cards in the detailed version.</summary>
    static Bitmap DrawnBackground(Content content, bool light)
    {
        var bitmap = new Bitmap(Width, Height);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Gray(58, light));
        using var card = new SolidBrush(Gray(26, light));
        for (int k = 0; k < Panels.Length; k++)
        {
            var (left, right, accent) = Panels[k];
            FillRounded(g, light ? Brushes.White : Brushes.Black, Rectangle.FromLTRB(left, 14, right, 472));
            using var plate = new SolidBrush(content == Content.StatsDetailed ? accent : Gray(255, light));
            FillRounded(g, plate, Rectangle.FromLTRB(Squares[k].Left, 31, Squares[k].Right, 76));
            if (content != Content.StatsDetailed) continue;
            for (int i = 0; i < 6; i++) FillRounded(g, card, Card(k, i));
        }
        return bitmap;
    }

    /// <summary>A grey of the dark version, or its opposite for the light one.</summary>
    static Color Gray(int dark, bool light) => light ? Color.FromArgb(255 - dark, 255 - dark, 255 - dark) : Color.FromArgb(dark, dark, dark);

    static void FillRounded(Graphics g, Brush brush, Rectangle r)
    {
        const int d = 14;
        using var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        g.FillPath(brush, path);
    }

    static void DrawCards(Graphics g, Readings r, bool light)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var family = new FontFamily(Typeface.Name);
        using var dim = new SolidBrush(Gray(190, light));

        // Draws text with capitals of the given height standing on a baseline, squeezed if it is wider than there is room for, and returns its width.
        float Text(string text, float x, float baseline, float height, Brush brush, bool alignRight, float room = float.MaxValue)
        {
            using var path = new GraphicsPath();
            path.AddString(text, family, (int)FontStyle.Bold, 100, PointF.Empty, StringFormat.GenericTypographic);
            using var reference = new GraphicsPath();
            reference.AddString("H", family, (int)FontStyle.Bold, 100, PointF.Empty, StringFormat.GenericTypographic);
            RectangleF bounds = path.GetBounds(), capital = reference.GetBounds();
            float scale = height / capital.Height, width = Math.Min(bounds.Width * scale, room), across = bounds.Width > 0 ? width / bounds.Width : scale;
            using var place = new Matrix(across, 0, 0, scale, (alignRight ? x - width : x) - bounds.Left * across, baseline - capital.Bottom * scale);
            path.Transform(place);
            g.FillPath(brush, path);
            return width;
        }

        void Square(int square, params (string Label, double? Value, string Format, string Unit)[] cards)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                var area = Card(square, i);
                var (label, value, format, unit) = cards[i];
                // The label has the top of the card to itself, so a number can be as wide as the card.
                Text(label, area.Left + 12, area.Top + 20, 15, dim, false);
                float baseline = area.Bottom - 4, right = area.Right - 14;
                using var stopLight = StopLight(square, label, value, light) is { } colour ? new SolidBrush(colour) : null;
                if (unit != "") right -= Text(unit, right, baseline, 40, stopLight ?? dim, true) + 8;
                Text(Format(value, format), right, baseline, NumberHeight, stopLight ?? (light ? Brushes.Black : Brushes.White), true, right - area.Left - 10);
            }
        }

        // Each line is one column, from the top down. Fans are in RPM and clocks in MHz, left out so the numbers can be large.
        Square(0, ("TEMP", r.CpuTemp, "F0", "°C"), ("POWER", r.CpuPower, "F0", "W"), ("CORE CLOCK", r.CpuClock, "F0", ""),
            ("USAGE", r.CpuUsage, "F0", "%"), ("FAN", r.CpuFan, "F0", ""), ("BUSIEST CORE", r.CpuBusiest, "F0", "%"));
        Square(1, ("TEMP", r.GpuTemp, "F0", "°C"), ("POWER", r.GpuPower, "F0", "W"), ("CORE CLOCK", r.GpuClock, "F0", ""),
            ("USAGE", r.GpuUsage, "F0", "%"), ("FAN", r.GpuFan, "F0", ""), ("VRAM USED", r.GpuMemoryUsed, "F1", "GB"));
        // DDR memory transfers twice per clock.
        Square(2, ("TEMP", r.RamTemp, "F0", "°C"), ("CAS LATENCY", r.RamLatency, "'CL'0", ""), ("USED", r.RamUsed, "F1", "GB"),
            ("USAGE", r.RamUsage, "F0", "%"), ("SPEED", r.RamClock * 2, "F0", "MT/s"), ("FREE", r.RamFree, "F1", "GB"));
    }

    /// <summary>The numbers on a transparent 1920x480 picture, to go over the background.</summary>
    public static Bitmap DrawNumbers(Readings? readings, Content content, bool light)
    {
        var r = readings ?? new Readings();
        var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        // The detailed version's title plates are coloured in both versions; the plain light one has black plates.
        Brush ink = light ? Brushes.Black : Brushes.White, title = light && content != Content.StatsDetailed ? Brushes.White : Brushes.Black;

        void Text(string text, float x, float y, int points, StringAlignment alignment, Brush? brush = null)
        {
            using var font = new Font(Typeface.Name, points * 96 / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var format = new StringFormat { Alignment = alignment };
            g.TranslateTransform(x, y + points * 0.025f);
            g.ScaleTransform(Typeface.ScaleX, Typeface.ScaleY);
            g.DrawString(text, font, brush ?? ink, 0, 0, format);
            g.ResetTransform();
        }

        void Processor(string name, float titleX, float left, float right, double? temp, double? usage, double? power)
        {
            Text(name, titleX, 33, 28, StringAlignment.Center, title);
            Text(Format(power, "F1"), left, 151, 71, StringAlignment.Far);
            Text("W", left + 6, 180, 48, StringAlignment.Center);
            Text(Format(usage), left - 43, 347, 71, StringAlignment.Far);
            Text("%", left - 28, 376, 47, StringAlignment.Center);
            Text(Format(temp), right, 135, 193, StringAlignment.Far);
            Text("°C", right + 2, 168, 75, StringAlignment.Center);
        }

        if (content == Content.StatsDetailed)
        {
            Text("CPU", 348, 33, 28, StringAlignment.Center, title);
            Text("GPU", 952, 33, 28, StringAlignment.Center, title);
            Text("RAM", 1578, 33, 28, StringAlignment.Center, title);
            DrawCards(g, r, light);
            return bitmap;
        }

        // Positions and sizes from here on are the theme's own.
        Processor("GPU", 348, 233, 590, r.GpuTemp, r.GpuUsage, r.GpuPower);
        Processor("CPU", 1578, 1460, 1808, r.CpuTemp, r.CpuUsage, r.CpuPower);

        Text("RAM", 952, 33, 28, StringAlignment.Center, title);
        Text(Format(r.RamUsage), 1078, 135, 193, StringAlignment.Far);
        Text("%", 1119, 149, 144, StringAlignment.Center);
        // Not in the original theme, which only shows RAM usage.
        if (r.RamTemp != null) Text($"{Format(r.RamTemp)} °C", 963, 388, 36, StringAlignment.Center);
        return bitmap;
    }

    static string Format(double? value, string format = "F0") => value?.ToString(format, CultureInfo.InvariantCulture) ?? "--";
}
