// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text.Json;

namespace L3Debloat;

/// <summary>A built-in theme from the themes folder: a still background, a picture of every digit in each line's own lettering,
/// and a picture for each state of each meter. Made by tools/theme-builder, so the app needs no fonts and no drawing code per theme.</summary>
public sealed class ThemePack : IDisposable
{
    const int Width = 1920, Height = 480;
    const string Digits = "0123456789.-";
    /// <summary>What counts as a full power meter. RAM's is all of its memory.</summary>
    const double GpuWatts = 400, CpuWatts = 200;

    // The names in theme.json. A line can have several looks (smaller at three digits, another colour when hot):
    // Pick names the reading that chooses the look and Map gives the look for each of its values, 0 to 100.
    sealed record Model(Line[] Lines, float[][] Sprites, Meter[] Meters, int[][] Frames);
    sealed record Line(string? Pick, int[]? Map, Look[] Looks);
    sealed record Look(string Anchor, float S, float E, float Bx, float By, float Ux, float Uy, Part[] Parts);
    sealed record Part(string? Lit, string? V, string? Fmt, float Gap, float W, int Sprite, Dictionary<string, float[]>? G, float[]? K);
    sealed record Meter(string V, int[] States);

    readonly Model _model;
    readonly Bitmap _glyphs;
    readonly byte[] _meterFile;
    readonly Dictionary<int, Bitmap> _frames = []; // the meter pictures on show, by frame number

    public Bitmap Background { get; }

    static string Folder => Path.Combine(AppContext.BaseDirectory, "themes");

    /// <summary>Every theme in the themes folder, by name.</summary>
    public static string[] Names() => !Directory.Exists(Folder) ? [] :
        [.. Directory.GetDirectories(Folder).Where(d => File.Exists(Path.Combine(d, "theme.json"))).Select(d => Path.GetFileName(d)).Order(StringComparer.OrdinalIgnoreCase)];

    /// <exception cref="IOException">The theme's files are missing or damaged.</exception>
    public ThemePack(string name)
    {
        string folder = Path.Combine(Folder, name);
        try
        {
            _model = JsonSerializer.Deserialize<Model>(File.ReadAllText(Path.Combine(folder, "theme.json")), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new IOException("theme.json is empty.");
            Background = Open(File.ReadAllBytes(Path.Combine(folder, "background.png")));
            _glyphs = Open(File.ReadAllBytes(Path.Combine(folder, "glyphs.png")));
            _meterFile = File.ReadAllBytes(Path.Combine(folder, "meters.bin"));
        }
        catch (Exception e) when (e is JsonException or ArgumentException or OutOfMemoryException or UnauthorizedAccessException)
        {
            throw new IOException($"Can't read the theme \"{name}\".", e);
        }
    }

    /// <summary>A copy that doesn't keep the file or the bytes open, at the same scale as everything else.</summary>
    static Bitmap Open(byte[] png)
    {
        using var stream = new MemoryStream(png);
        using var file = Image.FromStream(stream);
        var bitmap = new Bitmap(file.Width, file.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(file, new Rectangle(0, 0, file.Width, file.Height), 0, 0, file.Width, file.Height, GraphicsUnit.Pixel);
        return bitmap;
    }

    static double? Value(Readings r, string key) => key switch
    {
        "0.t" => r.GpuTemp, "0.u" => r.GpuUsage, "0.p" => r.GpuPower, "0.pf" => r.GpuPower / GpuWatts,
        "1.t" => r.RamTemp, "1.u" => r.RamUsage, "1.p" => r.RamUsed, "1.pf" => r.RamUsed / (r.RamUsed + r.RamFree),
        "2.t" => r.CpuTemp, "2.u" => r.CpuUsage, "2.p" => r.CpuPower, "2.pf" => r.CpuPower / CpuWatts,
        _ => null,
    };

    /// <summary>A reading as one of the 101 states of a meter or a look.</summary>
    static int State(Readings r, string key)
    {
        double value = Value(r, key) ?? 0;
        if (double.IsNaN(value)) return 0;
        return (int)Math.Clamp(Math.Round(key.EndsWith('f') ? value * 100 : value, MidpointRounding.AwayFromZero), 0, 100);
    }

    /// <summary>A reading the way the theme writes it. RAM in use has one decimal; everything else is whole.</summary>
    static string Text(Readings r, Part part)
    {
        double? value = Value(r, part.V!);
        if (value == null) return "--";
        string text = value.Value.ToString(part is { V: "1.p", Fmt: "raw" } ? "F1" : "F0", CultureInfo.InvariantCulture);
        return part.Fmt!.StartsWith("pad") ? text.PadLeft(int.Parse(part.Fmt[3..], CultureInfo.InvariantCulture), '0') : text;
    }

    /// <summary>The meters and numbers on a transparent 1920x480 picture, to go over the background.</summary>
    public Bitmap DrawReadings(Readings? readings)
    {
        var r = readings ?? new Readings();
        var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.InterpolationMode = InterpolationMode.NearestNeighbor; // every picture is drawn at its own size, pixel for pixel
        g.PixelOffsetMode = PixelOffsetMode.Half;

        var wanted = _model.Meters.Select(m => m.States[State(r, m.V)]).Where(f => f >= 0).ToHashSet();
        foreach (int old in _frames.Keys.Where(f => !wanted.Contains(f)).ToList())
        {
            _frames[old].Dispose();
            _frames.Remove(old);
        }
        foreach (var meter in _model.Meters)
        {
            int frame = meter.States[State(r, meter.V)];
            if (frame < 0) continue; // this state is the background itself
            int[] at = _model.Frames[frame]; // offset in the file, length, x, y
            if (!_frames.TryGetValue(frame, out var picture)) _frames[frame] = picture = Open(_meterFile[at[0]..(at[0] + at[1])]);
            g.DrawImage(picture, new Rectangle(at[2], at[3], picture.Width, picture.Height), 0, 0, picture.Width, picture.Height, GraphicsUnit.Pixel);
        }

        foreach (var line in _model.Lines)
        {
            var look = line.Looks[line.Pick == null ? 0 : line.Map![State(r, line.Pick)]];
            // First where each piece sits along the line, then the whole line is moved to its anchor.
            var pieces = new List<(int Sprite, float X)>();
            float x = 0;
            foreach (var part in look.Parts)
            {
                x += part.Gap;
                if (part.Lit != null)
                {
                    if (part.Sprite >= 0) pieces.Add((part.Sprite, x));
                    x += part.W;
                    continue;
                }
                string text = Text(r, part);
                for (int i = 0; i < text.Length; i++)
                {
                    float[] glyph = part.G![text[i].ToString()]; // its width as the last digit, its picture
                    if (glyph[1] >= 0) pieces.Add(((int)glyph[1], x));
                    x += i < text.Length - 1 ? part.K![Digits.IndexOf(text[i]) * Digits.Length + Digits.IndexOf(text[i + 1])] : glyph[0];
                }
            }
            float start = look.Anchor == "start" ? look.S : look.Anchor == "end" ? look.E - x : (look.S + look.E - x) / 2;
            foreach (var (sprite, offset) in pieces)
            {
                float[] s = _model.Sprites[sprite]; // x, y, width and height on the sheet, then where its corner goes from the pen
                float along = start + offset;
                int left = (int)MathF.Round(look.Ux * along + look.Bx + s[4]), top = (int)MathF.Round(look.Uy * along + look.By + s[5]);
                g.DrawImage(_glyphs, new Rectangle(left, top, (int)s[2], (int)s[3]), (int)s[0], (int)s[1], (int)s[2], (int)s[3], GraphicsUnit.Pixel);
            }
        }
        return bitmap;
    }

    public void Dispose()
    {
        Background.Dispose();
        _glyphs.Dispose();
        foreach (var frame in _frames.Values) frame.Dispose();
    }
}
