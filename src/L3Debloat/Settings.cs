// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Text.Json;

namespace L3Debloat;

/// <summary>Stats and StatsDetailed are the black and white theme; Theme is one of the built-in themes, named in Settings.Theme.</summary>
public enum Content { Picture, Stats, StatsDetailed, Theme }

public sealed record Settings
{
    public Content Content { get; init; } = Content.StatsDetailed;
    /// <summary>The stats in black on white instead of white on black.</summary>
    public bool Light { get; init; }
    public string? Picture { get; init; }
    /// <summary>The built-in theme's folder name under themes.</summary>
    public string? Theme { get; init; }
    public Orientation Orientation { get; init; } = Orientation.LandscapeFlipped;
    public int ScreenBrightness { get; init; } = 100;
    /// <summary>Percent; 100 shows the picture as it is.</summary>
    public int ScreenContrast { get; init; } = 100;
    /// <summary>-100 (cool) to 100 (warm).</summary>
    public int ScreenTone { get; init; }
    public int LightColor { get; init; } = Color.White.ToArgb();
    public int LightBrightness { get; init; } // 0 = off
    /// <summary>Fan speed in percent, or null to follow the motherboard's fan header.</summary>
    public int? FanPercent { get; init; }

    public Color ScaledLight()
    {
        var c = Color.FromArgb(LightColor);
        int Scale(int v) => v * Math.Clamp(LightBrightness, 0, 100) / 100;
        return Color.FromArgb(Scale(c.R), Scale(c.G), Scale(c.B));
    }

    static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static Settings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
            return s != null && Enum.IsDefined(s.Content) && Enum.IsDefined(s.Orientation) ? s : new();
        }
        catch (Exception e) when (e is IOException or JsonException) { return new(); }
    }

    public void Save()
    {
        File.WriteAllText(FilePath + ".new", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(FilePath + ".new", FilePath, overwrite: true);
    }
}
