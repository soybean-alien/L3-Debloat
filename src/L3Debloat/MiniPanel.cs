// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Drawing.Drawing2D;

namespace L3Debloat;

/// <summary>A small window that stays on top and shows the same 18 readings as the screen.</summary>
public sealed class MiniPanel : Form
{
    Bitmap _background;
    bool _light;
    Readings? _readings;

    public MiniPanel(Readings? readings, bool light)
    {
        _background = StatsTheme.Background(Content.StatsDetailed, _light = light);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.Black;
        ClientSize = new Size(960, 240);
        Update(readings);
    }

    public void SetLight(bool light)
    {
        var old = _background;
        _background = StatsTheme.Background(Content.StatsDetailed, _light = light);
        old.Dispose();
        Invalidate();
    }

    public void Update(Readings? readings)
    {
        _readings = readings;
        Text = "L3 Debloat";
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        float scale = Math.Min(ClientSize.Width / (float)_background.Width, ClientSize.Height / (float)_background.Height);
        if (scale <= 0) return;
        float width = _background.Width * scale, height = _background.Height * scale;
        var area = new RectangleF((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
        using var numbers = StatsTheme.DrawNumbers(_readings, Content.StatsDetailed, _light);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(_background, area);
        e.Graphics.DrawImage(numbers, area);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _background.Dispose();
        base.Dispose(disposing);
    }
}
