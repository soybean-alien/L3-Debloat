// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

public sealed class MainForm : Form
{
    readonly Label _screenStatus = StatusLabel(), _lightStatus = StatusLabel(), _fanStatus = StatusLabel(), _sensorStatus = StatusLabel();
    readonly NotifyIcon _tray;
    readonly Worker _worker;
    Settings _settings = Settings.Load();
    MiniPanel? _panel;
    PcInfoForm? _info;
    Readings? _readings;
    bool _startInTray, _exiting;

    public MainForm(bool startInTray)
    {
        _startInTray = startInTray;
        Text = "L3 Debloat";
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StartPosition = FormStartPosition.CenterScreen;

        // One list for everything the screen can show: the black and white theme four ways, the built-in themes, then your own picture.
        (string Name, Content Content, bool Light)[] plain =
        [
            ("Black on White", Content.Stats, true), ("White on Black", Content.Stats, false),
            ("Black on White, 6 per square", Content.StatsDetailed, true), ("White on Black, 6 per square", Content.StatsDetailed, false),
        ];
        string[] packs = ThemePack.Names();
        const string OwnPicture = "Custom picture...";
        var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, MaxDropDownItems = 18, AccessibleName = "Theme" };
        theme.Items.AddRange([.. plain.Select(p => p.Name), .. packs, OwnPicture]);
        // A sun while dark and a moon while light: the button shows what a click switches to. Only the black and white theme has both.
        var mode = new Button { Size = new Size(40, 34), Font = new Font("Segoe MDL2 Assets", 12) };
        var hint = new ToolTip();
        void ShowChoice()
        {
            bool blackAndWhite = _settings.Content is Content.Stats or Content.StatsDetailed;
            theme.SelectedIndex = theme.FindStringExact(_settings.Content switch
            {
                Content.Picture => OwnPicture,
                Content.Theme => _settings.Theme ?? "",
                _ => plain.First(p => p.Content == _settings.Content && p.Light == _settings.Light).Name,
            });
            mode.Enabled = blackAndWhite;
            mode.Text = _settings.Light ? "\uE708" : "\uE706";
            mode.AccessibleName = _settings.Light ? "Switch to dark" : "Switch to light";
            hint.SetToolTip(mode, mode.AccessibleName);
        }
        ShowChoice();
        // Only a choice made by hand lands here, and after the list has closed, so the file window can open over it.
        theme.SelectionChangeCommitted += (_, _) => BeginInvoke(() =>
        {
            int index = theme.SelectedIndex;
            if (index < 0) return;
            if (index < plain.Length) Change(_settings with { Content = plain[index].Content, Light = plain[index].Light });
            else if (index < plain.Length + packs.Length) Change(_settings with { Content = Content.Theme, Theme = packs[index - plain.Length] });
            else
            {
                using var dialog = new OpenFileDialog { Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif" };
                if (dialog.ShowDialog(this) == DialogResult.OK) Change(_settings with { Content = Content.Picture, Picture = dialog.FileName });
            }
            ShowChoice(); // back to what is on the screen if no picture was chosen
            _panel?.SetLight(_settings.Light);
        });
        mode.Click += (_, _) =>
        {
            Change(_settings with { Light = !_settings.Light });
            ShowChoice();
            _panel?.SetLight(_settings.Light);
        };
        var orientation = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        orientation.Items.AddRange(["Portrait", "Landscape", "Portrait (flipped)", "Landscape (flipped)"]);
        orientation.SelectedIndex = (int)_settings.Orientation;
        orientation.SelectedIndexChanged += (_, _) => Change(_settings with { Orientation = (Orientation)orientation.SelectedIndex });
        var screenBrightness = Slider(0, _settings.ScreenBrightness, v => Change(_settings with { ScreenBrightness = v }));

        var contrast = Slider(50, _settings.ScreenContrast, v => Change(_settings with { ScreenContrast = v }), 200);
        var tone = Slider(-100, _settings.ScreenTone, v => Change(_settings with { ScreenTone = v }), 100, v => v == 0 ? "Neutral" : v > 0 ? $"Warm {v}" : $"Cool {-v}");

        // Red, green and blue from 0 to 255, the numbers the lights are sent. The patch shows the mix.
        var mix = Color.FromArgb(_settings.LightColor);
        var patch = new Panel { Size = new Size(80, 24), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(mix.R, mix.G, mix.B), AccessibleName = "Light color" };
        Panel Channel(int value, Func<Color, int, Color> with) => Slider(0, value, v =>
        {
            patch.BackColor = with(patch.BackColor, v);
            Change(_settings with { LightColor = patch.BackColor.ToArgb() });
        }, 255, v => $"{v}");
        var red = Channel(mix.R, (c, v) => Color.FromArgb(v, c.G, c.B));
        var green = Channel(mix.G, (c, v) => Color.FromArgb(c.R, v, c.B));
        var blue = Channel(mix.B, (c, v) => Color.FromArgb(c.R, c.G, v));
        var lightBrightness = Slider(0, _settings.LightBrightness, v => Change(_settings with { LightBrightness = v }));

        var speed = Slider(FanDriver.MinPercent, _settings.FanPercent ?? 50, v => Change(_settings with { FanPercent = v }));
        speed.Enabled = _settings.FanPercent != null;
        var motherboard = new CheckBox { Text = "Follow the motherboard", AutoSize = true, Checked = _settings.FanPercent == null };
        motherboard.CheckedChanged += (_, _) =>
        {
            speed.Enabled = !motherboard.Checked;
            Change(_settings with { FanPercent = motherboard.Checked ? null : ((TrackBar)speed.Controls[0]).Value });
        };

        var panel = new Button { Text = "Open mini panel", AutoSize = true };
        panel.Click += (_, _) => ShowPanel();
        var info = new Button { Text = "PC info", AutoSize = true };
        info.Click += (_, _) => ShowInfo();

        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(12, 12, 12, 2) };
        layout.Controls.Add(Section("Screen", _screenStatus, ("Theme", theme), ("Light or dark", mode), ("Orientation", orientation), ("Brightness", screenBrightness), ("Contrast", contrast), ("White tone", tone)));
        layout.Controls.Add(Section("Sensors", _sensorStatus, ("On this monitor", panel), ("Hardware", info)));
        layout.Controls.Add(Section("Lights", _lightStatus, ("Color", patch), ("Red", red), ("Green", green), ("Blue", blue), ("Brightness", lightBrightness)));
        layout.Controls.Add(Section("Wireless fans", _fanStatus, ("Control", motherboard), ("Speed", speed)));
        var autostart = new CheckBox { Text = Autostart.Available ? "Start with Windows, in the tray" : "Start with Windows (installed copy only)", AutoSize = true, Enabled = Autostart.Available, Checked = Autostart.IsOn, Margin = new Padding(6, 0, 3, 10) };
        autostart.CheckedChanged += (_, _) =>
        {
            if (autostart.Checked == Autostart.IsOn) return;
            try { Autostart.IsOn = autostart.Checked; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                MessageBox.Show(this, "Windows didn't accept the change: " + e.Message, Text);
                autostart.Checked = Autostart.IsOn;
            }
        };
        layout.Controls.Add(autostart);
        Controls.Add(layout);

        // Always there, window open or not: its Exit is the only way to quit.
        _tray = new NotifyIcon { Icon = Icon, Text = "L3 Debloat", Visible = true };
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Restore(); };
        _tray.ContextMenuStrip = new ContextMenuStrip();
        _tray.ContextMenuStrip.Items.Add("Open", null, (_, _) => Restore());
        _tray.ContextMenuStrip.Items.Add("Mini panel", null, (_, _) => ShowPanel());
        _tray.ContextMenuStrip.Items.Add("PC info", null, (_, _) => ShowInfo());
        _tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) =>
        {
            _exiting = true;
            Close();
        });

        _ = Handle; // the worker reports through this window, so it must exist first
        _worker = new Worker(_settings, status => BeginInvoke(() =>
        {
            _screenStatus.Text = status.Screen;
            _lightStatus.Text = status.Lights;
            _fanStatus.Text = status.Fans;
            _sensorStatus.Text = status.Sensors;
            _readings = status.Readings;
            _panel?.Update(_readings);
        }));
    }

    protected override void SetVisibleCore(bool value)
    {
        if (_startInTray) (_startInTray, value) = (false, false); // the first show is Windows Forms' own
        base.SetVisibleCore(value);
    }

    public void Restore()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void ShowPanel()
    {
        if (_panel == null)
        {
            try { _panel = new MiniPanel(_readings, _settings.Light); }
            catch (IOException)
            {
                MessageBox.Show(this, "The theme's background.png is missing.", Text);
                return;
            }
            _panel.FormClosed += (_, _) => _panel = null;
            _panel.Show();
        }
        _panel.Activate();
    }

    void ShowInfo()
    {
        if (_info == null)
        {
            _info = new PcInfoForm(PcInfo.Read());
            _info.FormClosed += (_, _) => _info = null;
            _info.Show();
        }
        _info.Activate();
    }

    void Change(Settings settings)
    {
        _settings = settings;
        _worker.Apply(settings);
    }

    // Minimize and the X both go to the tray, because the screen and fans need the app running. Only Exit on the tray menu quits.
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) Hide();
    }

    /// <summary>True when a close only hides the window: the user's X or Alt+F4. Exit, Windows shutting down and Task Manager really close.</summary>
    public static bool HidesOnClose(CloseReason reason, bool exiting) => reason == CloseReason.UserClosing && !exiting;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || !HidesOnClose(e.CloseReason, _exiting)) return;
        e.Cancel = true;
        Hide();
        SaveSettings(); // the app may now run for weeks before it quits
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _worker.Dispose(); // first: the screen must get the rest of its picture whatever happens next
        SaveSettings();
        _tray.Dispose();
        base.OnFormClosed(e);
    }

    void SaveSettings()
    {
        try { _settings.Save(); }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { MessageBox.Show("The settings couldn't be saved: " + x.Message, Text); }
    }

    static Label StatusLabel() => new() { AutoSize = true, MaximumSize = new Size(420, 0), ForeColor = SystemColors.GrayText, Text = "Looking for it...", Margin = new Padding(3, 6, 3, 6) };

    static GroupBox Section(string title, Label status, params (string Name, Control Control)[] rows)
    {
        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        foreach (var (name, control) in rows)
        {
            table.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left });
            table.Controls.Add(control);
        }
        table.Controls.Add(status);
        table.SetColumnSpan(status, 2);
        return new GroupBox { Text = title, AutoSize = true, MinimumSize = new Size(460, 0), Controls = { table }, Margin = new Padding(0, 0, 0, 10) };
    }

    static Panel Slider(int minimum, int value, Action<int> changed, int maximum = 100, Func<int, string>? show = null)
    {
        show ??= v => $"{v}%";
        value = Math.Clamp(value, minimum, maximum);
        var bar = new TrackBar { Minimum = minimum, Maximum = maximum, Value = value, TickStyle = TickStyle.None, Width = 260, Height = 30, AutoSize = false };
        var text = new Label { Text = show(value), Location = new Point(265, 4), AutoSize = true };
        bar.ValueChanged += (_, _) =>
        {
            text.Text = show(bar.Value);
            changed(bar.Value);
        };
        return new Panel { Width = 324, Height = 32, Controls = { bar, text } };
    }
}
