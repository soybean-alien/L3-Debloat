// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

public sealed record Status(string Screen, string Lights, string Fans, string Sensors, Readings? Readings);

/// <summary>The only thread that touches USB. Finds the devices, applies the settings, and reopens anything unplugged.</summary>
public sealed class Worker : IDisposable
{
    /// <summary>How long a screen that failed is left alone. It drops a half-sent picture after 2.1 seconds without any data (measured
    /// 12/25/2026); until then it takes every command for more of that picture.</summary>
    const int ScreenRestMs = 5000;
    const string InUse = "In use by another program (L-Connect?)";

    readonly Thread _thread;
    readonly AutoResetEvent _wake = new(false);
    readonly Action<Status> _report;
    volatile Settings _settings;
    volatile bool _stop;

    ScreenDriver? _screen;
    long _screenRestUntil; // Environment.TickCount64
    int _screenFailures; // in a row
    RingDriver? _ring;
    FanDriver? _fans;
    MotherboardDriver? _motherboard;
    Color? _motherboardColor; // what the motherboard last received
    Settings? _shown; // what the screen last received; null after (re)connecting
    ThemePack? _pack; // the built-in theme on show
    string? _packName;
    byte[] _background = []; // the JPEG under the numbers
    bool _wholeFrames; // the numbers are part of the JPEG, because they were too much for the overlay
    readonly BuiltInSensors _builtIn = new();
    readonly ChipSensors _chips = new();
    readonly Sensors _hwinfo = new(); // only for what this PC's chips don't give us
    Readings? _readings; // the numbers on the screen, when _numbersShown
    bool _numbersShown;
    string _screenVersion = "";
    int _round;

    public Worker(Settings settings, Action<Status> report)
    {
        _settings = settings;
        _report = report;
        _thread = new Thread(Run) { IsBackground = true, Name = "USB" };
        _thread.Start();
    }

    public void Apply(Settings settings)
    {
        _settings = settings;
        _wake.Set();
    }

    void Run()
    {
        while (!_stop)
        {
            var s = _settings;
            var readings = _builtIn.Read().FilledFrom(_chips.Read()).FilledFrom(_hwinfo.Read());
            string? ring = Guard(() => KeepRingOff(), () => { _ring?.Dispose(); _ring = null; });
            _report(new Status(
                ScreenStatus(s, readings) + (ring == null ? "" : $"\nCan't turn the ring off: {ring}"),
                Guard(() => UpdateMotherboard(s), () => { _motherboard?.Dispose(); _motherboard = null; })!,
                Guard(() => UpdateFans(s), () => { _fans?.Dispose(); _fans = null; })!,
                SensorStatus(readings, _chips.Problem), readings));
            _round++;
            _wake.WaitOne(1000);
        }
        _screen?.Dispose();
        _pack?.Dispose();
        _ring?.Dispose();
        _fans?.Dispose();
        _motherboard?.Dispose();
        _builtIn.Dispose();
        _chips.Dispose();
    }

    string _screenProblem = "";

    string ScreenStatus(Settings s, Readings readings)
    {
        if (Environment.TickCount64 < _screenRestUntil) return _screenProblem;
        bool failed = false;
        string status = Guard(() => UpdateScreen(s, readings), () =>
        {
            failed = true;
            _screen?.Dispose();
            _screen = null;
            _screenRestUntil = Environment.TickCount64 + ScreenRestMs;
        })!;
        _screenFailures = failed ? _screenFailures + 1 : 0;
        if (_screenFailures >= 3) status = "Not answering. Unplug the screen's USB cable, wait 10 seconds and plug it back in.";
        return _screenProblem = status;
    }

    static string? Guard(Func<string?> update, Action close)
    {
        try { return update(); }
        catch (IOException e) // unplugged or not answering: reopen on the next round, and say why
        {
            close();
            return $"Reconnecting: {e.Message}";
        }
    }

    string UpdateScreen(Settings s, Readings? readings)
    {
        if (_screen == null)
        {
            var result = UsbDevice.TryOpen(ScreenDriver.InterfaceGuid, ScreenDriver.Vid, ScreenDriver.Pid, 2000, 1000, out var usb);
            if (usb == null) return result == OpenResult.InUse ? InUse : "Not connected";
            _screen = new ScreenDriver(usb);
            _shown = null;
            _screenVersion = _screen.GetVersion() ?? "no version reply";
        }
        else if (_round % 5 == 0) _screen.GetVersion(); // notices an unplugged screen while nothing changes

        if (_shown == null || _shown.ScreenBrightness != s.ScreenBrightness) _screen.SetBrightness(s.ScreenBrightness);
        bool stats = s.Content != Content.Picture, theme = s.Content == Content.Theme;
        if (!theme)
        {
            _pack?.Dispose();
            _pack = null;
        }
        else if (_pack == null || _packName != s.Theme)
        {
            _pack?.Dispose();
            _pack = null;
            _shown = null; // even if the new theme can't be read, the old one must not stay under its name
            if (s.Theme == null) return "Connected, no theme chosen";
            try { _pack = new ThemePack(_packName = s.Theme); }
            catch (IOException) { return $"The theme \"{s.Theme}\" is missing files"; }
        }
        // The themes are landscape only.
        var orientation = !stats ? s.Orientation
            : s.Orientation is Orientation.PortraitFlipped or Orientation.LandscapeFlipped ? Orientation.LandscapeFlipped : Orientation.Landscape;

        string text = $"Connected ({_screenVersion})";
        if (!stats && s.Picture == null) text = "Connected, no picture chosen";
        else if (_shown == null || _shown with { ScreenBrightness = s.ScreenBrightness, LightColor = s.LightColor, LightBrightness = s.LightBrightness, FanPercent = s.FanPercent } != s)
        {
            try
            {
                using var own = theme ? null : stats ? StatsTheme.Background(s.Content, s.Light) : Image.FromFile(s.Picture!);
                _background = ScreenDriver.RenderJpeg(own ?? _pack!.Background, orientation, s.ScreenContrast, s.ScreenTone);
            }
            catch (Exception e) when (e is IOException or OutOfMemoryException or ArgumentException) // GDI+ says "out of memory" for a bad picture
            {
                return stats ? "The theme's background.png is missing" : "Can't open the picture";
            }
            if (_shown == null || _shown.Content != s.Content || _shown.Theme != s.Theme || _shown.Orientation != s.Orientation)
            {
                _screen.Prepare(); // also takes the last theme's numbers away
                _screen.SetOrientation(orientation);
            }
            _screen.ShowJpeg(_background);
            _numbersShown = _wholeFrames = false;
        }
        _shown = s;
        if (!stats) return text;

        if (!_numbersShown || readings != _readings)
        {
            Bitmap Numbers() => theme ? _pack!.DrawReadings(readings) : StatsTheme.DrawNumbers(readings, s.Content, s.Light);
            using var numbers = Numbers();
            ScreenColor.Apply(numbers, s.ScreenContrast, s.ScreenTone);
            byte[] overlay = ScreenDriver.RenderOverlay(numbers);
            if (overlay.Length <= ScreenDriver.MaxImageBytes || !theme)
            {
                if (_wholeFrames) _screen.ShowJpeg(_background); // the plain background back under the numbers
                _screen.ShowOverlay(overlay);
                _wholeFrames = false;
            }
            else
            {
                // A theme whose meters fill the screen can be more than the overlay takes: the whole frame goes as one JPEG instead.
                using var frame = new Bitmap(_pack!.Background);
                using (var plain = Numbers())
                using (var g = Graphics.FromImage(frame))
                    g.DrawImage(plain, new Rectangle(0, 0, frame.Width, frame.Height), 0, 0, plain.Width, plain.Height, GraphicsUnit.Pixel);
                if (!_wholeFrames) _screen.ClearOverlay();
                _screen.ShowJpeg(ScreenDriver.RenderJpeg(frame, orientation, s.ScreenContrast, s.ScreenTone));
                _wholeFrames = true;
            }
            _readings = readings;
            _numbersShown = true;
        }
        return text;
    }

    static string SensorStatus(Readings readings, string? problem)
    {
        string missing = string.Join(", ", readings.Missing());
        return missing == "" ? "All 18 readings" : $"No reading: {missing}" + (problem == null ? "" : $"\n{problem}");
    }

    /// <summary>Null when the ring is dark or isn't there.</summary>
    string? KeepRingOff()
    {
        if (_ring == null)
        {
            var result = UsbDevice.TryOpen(FanDriver.InterfaceGuid, RingDriver.Vid, RingDriver.Pid, 1000, 50, out var usb);
            if (usb == null) return result == OpenResult.InUse ? "in use by another program" : null;
            _ring = new RingDriver(usb);
        }
        _ring.TurnOff();
        return null;
    }

    string UpdateMotherboard(Settings s)
    {
        if (_motherboard == null)
        {
            _motherboard = MotherboardDriver.TryOpen();
            if (_motherboard == null) return "Motherboard lights not found";
            _motherboardColor = null;
        }
        var color = s.ScaledLight();
        if (_motherboardColor != color || _round % 10 == 0) // repeated in case sleep reset the controller
        {
            _motherboard.SetColor(color);
            _motherboardColor = color;
        }
        return $"Motherboard connected. At this brightness the lights get red {color.R}, green {color.G}, blue {color.B}";
    }

    string UpdateFans(Settings s)
    {
        if (_fans == null)
        {
            var result = UsbDevice.TryOpen(FanDriver.InterfaceGuid, FanDriver.Vid, FanDriver.SenderPid, 1000, 50, out var sender);
            if (sender == null) return result == OpenResult.InUse ? InUse : "Wireless USB dongle not connected";
            result = UsbDevice.TryOpen(FanDriver.InterfaceGuid, FanDriver.Vid, FanDriver.ReceiverPid, 1000, 50, out var receiver);
            if (receiver == null)
            {
                sender.Dispose();
                return result == OpenResult.InUse ? InUse : "Wireless receiver not connected";
            }
            _fans = new FanDriver(sender, receiver);
        }
        var groups = _fans.Update(s.FanPercent, s.ScaledLight());
        if (groups.Count == 0) return "Dongle connected, no paired fans found";
        return string.Join("; ", groups.Select(g => $"{g.FanCount} fans: {string.Join(", ", g.Rpm.Take(g.FanCount))} RPM"));
    }

    public void Dispose()
    {
        _stop = true;
        _wake.Set();
        _thread.Join(5000);
    }
}
