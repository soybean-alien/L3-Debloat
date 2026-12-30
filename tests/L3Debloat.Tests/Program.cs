// L3 Debloat by soybean_alien
// GPL-3.0 License
//
// dotnet run                 offline checks, no hardware touched
// dotnet run -- render DIR   also saves every theme and the mini panel with sample numbers
// dotnet run -- sensors FILE  writes ten seconds of live readings to FILE (as administrator)
// dotnet run -- board R G B STOPFILE  holds one colour on the motherboard lights until STOPFILE exists (5 minutes at most)
// dotnet run -- cutoff       cuts a picture off partway, as a program that dies does, and checks the app gets the screen back
// dotnet run -- hardware     drives the real screen and turns its ring off (stop the L-Connect services first)
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using L3Debloat;
using Microsoft.Win32;
using Orientation = L3Debloat.Orientation;

if (args is ["hardware"]) return Hardware();
if (args is ["cutoff"]) return CutOff();
if (args is ["board"])
{
    using var mb = MotherboardDriver.Open();
    var info = mb?.Query();
    Console.WriteLine(info == null ? "no answer" : Convert.ToHexString(info) + "\n" + new string(info.Select(b => b is >= 32 and < 127 ? (char)b : '.').ToArray()));
    return 0;
}
if (args is ["board", var red, var green, var blue, var stop])
{
    // Holds one colour on the motherboard's lights until the stop file appears (5 minutes at most), to check it by eye.
    using var mb = MotherboardDriver.Open() ?? throw new IOException("The motherboard's light controller wasn't found.");
    var held = Color.FromArgb(int.Parse(red), int.Parse(green), int.Parse(blue));
    for (var end = DateTime.UtcNow.AddMinutes(5); DateTime.UtcNow < end && !File.Exists(stop); Thread.Sleep(200)) mb.SetColor(held);
    return 0;
}
if (args is ["sensors", var report]) return ReadSensors(report);

int failed = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failed++;
}

// Screen packet: decrypt it again and compare every field.
var packet = ScreenDriver.BuildPacket(0x65, [0, 0, 0, 3], [7, 8, 9], 0x01020304);
using (var des = DES.Create())
{
    des.Key = "slv3tuzx"u8.ToArray();
    var header = des.DecryptCbc(packet.AsSpan(0, 504), des.Key);
    Check("screen header", header.Length == 500 && header.AsSpan(0, 12).SequenceEqual(new byte[] { 0x65, 0, 0x1A, 0x6D, 4, 3, 2, 1, 0, 0, 0, 3 }));
    Check("screen trailer and payload", packet.Length == 515 && packet[510] == 0xA1 && packet[511] == 0x1A && packet[512..].SequenceEqual(new byte[] { 7, 8, 9 }));
}

// A screen that stops answering must get no further commands.
var silent = new PretendScreen { Answers = 1 };
var quiet = new ScreenDriver(silent);
quiet.SetBrightness(50);
bool threw = false;
try { quiet.Prepare(); } catch (IOException) { threw = true; }
Check("a missing reply stops the screen driver", threw && silent.Writes == 2);
var stale = new PretendScreen { Answers = 9, Leftover = [0x66] };
new ScreenDriver(stale).SetBrightness(50);
Check("an old reply is skipped", stale.Writes == 1 && stale.Unread == 0);

// A picture with a red left half: landscape is turned 90 degrees clockwise, so left ends up at the top.
using (var source = new Bitmap(1920, 480))
{
    using (var g = Graphics.FromImage(source)) { g.Clear(Color.Blue); g.FillRectangle(Brushes.Red, 0, 0, 960, 480); }
    var jpeg = ScreenDriver.RenderJpeg(source, Orientation.Landscape);
    using var shown = new Bitmap(new MemoryStream(jpeg));
    Check("picture is 480x1920", shown.Width == 480 && shown.Height == 1920);
    Check("landscape is turned clockwise", shown.GetPixel(240, 100).R > 200 && shown.GetPixel(240, 1800).B > 200);
}

var ring = RingDriver.OffPackets().ToList();
Check("ring off packets", ring.Count == 3 && ring.Select(p => (int)p[1]).SequenceEqual([0, 20, 40]) && ring.All(p => p.Length == 64 && p[0] == 0x11 && p[2..].All(b => b == 0)));

var board = MotherboardDriver.ColorPackets(Color.FromArgb(1, 2, 3), 0x00020100, 0x00000102).ToList(); // header chain blue-green-red, I/O cover red-green-blue
Check("motherboard packets", board.Count == 14 && board.All(p => p.Length == 64) && board[1].Take(3).SequenceEqual(new byte[] { 0xCC, 0x32, 3 })
    && Enumerable.Range(0, 8).All(z => board[2 + z].Take(18).SequenceEqual(new byte[] { 0xCC, (byte)(0x20 + z), (byte)(1 << z), 0, 0, 0, 0, 0, 0, 0, 0, 1, 255, 0, 3, 2, 1, 0 }))
    && board[10].Take(3).SequenceEqual(new byte[] { 0xCC, 0x28, 0xFF })
    && board[11].Take(5).SequenceEqual(new byte[] { 0xCC, 0x58, 0, 0, 57 }) && Enumerable.Range(0, 57).All(i => board[11][5 + i] == 3 - i % 3) && board[11][62] == 0
    && board[12].Take(5).SequenceEqual(new byte[] { 0xCC, 0x58, 57, 0, 39 }) && Enumerable.Range(0, 59).All(i => board[12][5 + i] == (i < 39 ? 3 - i % 3 : 0))
    && board[13].Take(5).SequenceEqual(new byte[] { 0xCC, 0x59, 0, 0, 18 }) && Enumerable.Range(0, 59).All(i => board[13][5 + i] == (i < 18 ? 1 + i % 3 : 0)));

// Compression: these bytes came out of L-Connect's own yuz.dll.
Check("tinyuz equals vendor output (40 LEDs)", Convert.ToHexString(Tinyuz.SolidColor(Color.FromArgb(255, 0, 0), 40)) == "03000000F7FF00006E180300");
if (File.Exists(Vendor.Dll))
{
    bool all = true;
    foreach (var c in new[] { Color.Black, Color.White, Color.FromArgb(1, 2, 3), Color.FromArgb(9, 9, 200) })
        for (int leds = 2; leds <= 255; leds++)
        {
            var code = Tinyuz.SolidColor(c, leds);
            var output = new byte[leds * 3];
            Vendor.TuzDec(code, code.Length, output.Length, output);
            for (int i = 0; i < output.Length; i += 3) all &= output[i] == c.R && output[i + 1] == c.G && output[i + 2] == c.B;
        }
    Check("vendor decoder accepts every length from 2 to 255 LEDs", all);
}
else Console.WriteLine("SKIP  vendor decoder (L-Connect not installed)");

// Fan list: one valid record, one with a bad end marker.
var reply = new byte[448];
reply[0] = 0x10;
reply[1] = 2;
byte[] mac = [1, 2, 3, 4, 5, 6], master = [9, 8, 7, 6, 5, 4];
mac.CopyTo(reply, 4);
master.CopyTo(reply, 10);
reply[4 + 12] = 8; reply[4 + 13] = 2; reply[4 + 19] = 13; reply[4 + 24] = 23;
reply[4 + 28] = 0xF4; reply[4 + 29] = 0xB0; // flags in the high half, 0x4B0 = 1200 RPM
reply[4 + 36] = 80; reply[4 + 41] = 0x1C;
var groups = FanGroup.ParseList(reply);
Check("fan list", groups.Count == 1 && groups[0] is { FanCount: 3, Leds: 120, Channel: 8, RxType: 2 } && groups[0].Rpm[0] == 1200 && groups[0].Pwm[0] == 80);
Check("truncated fan list is safe", FanGroup.ParseList(reply[..40]).Count == 0 && FanGroup.ParseList([]).Count == 0);

Check("speed limits", FanDriver.ToPwm(null) == 6 && FanDriver.ToPwm(0) == 35 && FanDriver.ToPwm(100) == 255 && Enumerable.Range(0, 101).All(p => FanDriver.ToPwm(p) is not (153 or 154 or 155 or 6)));
var speed = FanDriver.SpeedFrame(groups[0], 1, 128);
Check("speed frame", speed.Length == 240 && speed[..21].SequenceEqual(new byte[] { 0x12, 0x10, 1, 2, 3, 4, 5, 6, 9, 8, 7, 6, 5, 4, 2, 8, 1, 128, 128, 128, 128 }));
var split = FanDriver.SplitRadio(8, 2, speed).ToList();
Check("radio split", split.Count == 4 && split[3][1] == 3 && split.SelectMany(p => p[4..]).SequenceEqual(speed));
var frames = FanDriver.ColorFrames(groups[0], 0x78010203, new byte[221]);
Check("color frames", frames.Count == 3 && frames.All(f => f[19] == 3) && frames[0][23] == 221 && frames[0][26] == 1 && frames[0][27] == 120 && frames[2][18] == 2);

// HWiNFO readings.
static SensorEntry Entry(string sensor, string label, string value, string raw) => new(sensor, label, value, raw);
List<SensorEntry> entries =
[
    Entry("System: GIGABYTE X570 AORUS MASTER", "Virtual Memory Load", "17.5 %", "17.5"),
    Entry("System: GIGABYTE X570 AORUS MASTER", "Physical Memory Used", "10187 MB", "10187"),
    Entry("System: GIGABYTE X570 AORUS MASTER", "Physical Memory Available", "55269 MB", "55269"),
    Entry("System: GIGABYTE X570 AORUS MASTER", "Physical Memory Load", "15.5 %", "15.5"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT", "Core 0 Clock (perf #1/2)", "4346.4 MHz", "4346.4"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT", "Core 1 Clock (perf #1/1)", "4569.9 MHz", "4569,9"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT", "Core 0 T0 Effective Clock", "4999.0 MHz", "4999"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT", "Total CPU Usage", "39.0 %", "39"),
    Entry("Memory Timings", "Memory Clock", "1788.2 MHz", "1788.2"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT: Enhanced", "CPU (Tctl/Tdie)", "62.0 °C", "62"),
    Entry("CPU [#0]: AMD Ryzen 9 5900XT: Enhanced", "CPU Package Power", "141.667 W", "141.667"),
    Entry("GIGABYTE X570 AORUS MASTER (ITE IT8688E)", "CPU", "61.0 °C", "61"),
    Entry("GIGABYTE X570 AORUS MASTER (ITE IT8688E)", "CPU", "2351 RPM", "2351"),
    Entry("DIMM Temperature Sensor", "DIMM[0] Temperature (P0 CHANNEL A/DIMM 0)", "35.8 °C", "35.75"),
    Entry("DIMM Temperature Sensor", "DIMM[2] Temperature (P0 CHANNEL B/DIMM 0)", "39.8 °C", "39.8"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Temperature", "78.8 °F", "78.8"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Memory Junction Temperature", "40.0 °C", "40"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Power", "51.323 W", "51.323"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Fan1", "0 RPM", "0"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Fan2", "1635 RPM", "1635"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Fan1", "42 %", "42"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Clock", "2745.0 MHz", "2745"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Memory Allocated", "2048 MB", "2048"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Memory Usage", "9.9 %", "9.9"),
    Entry("dGPU [#0]: NVIDIA GeForce RTX 5080", "GPU Core Load", "1.0 %", "1"),
];
var picked = Sensors.Pick(entries);
Check("HWiNFO readings", picked with { GpuTemp = Math.Round(picked.GpuTemp ?? 0, 3) } == new Readings(26, 1, 51.323, 1635, 2745, 2,
    39.8, 15.5, 10187 / 1024.0, 55269 / 1024.0, 1788.2, null, 62, 39, 141.667, 2351, 4569.9) && picked.Missing().SequenceEqual(["RAM CAS latency", "CPU busiest core"]));
picked = picked with { RamLatency = 18, CpuBusiest = 87 }; // come from the processor and Windows, not HWiNFO
Check("gaps are filled, own readings win", new Readings(GpuTemp: 1).FilledFrom(picked) == picked with { GpuTemp = 1 } && picked.FilledFrom(null) == picked);
var table = PcInfo.ParseBios([2, 8, 0, 0, 1, 2, 0, 3, .. "Maker\0Default string\0SN1\0\0"u8, 127, 4, 0, 0, 0, 0]);
Check("BIOS table", table.Count == 2 && table[0].Text(4) == "Maker" && table[0].Text(5) == null && table[0].Text(6) == null && table[0].Text(7) == "SN1" && table[0].Text(40) == null);
Check("cut-off BIOS table is safe", PcInfo.ParseBios([2, 8, 0, 0, 1]).Count == 0 && PcInfo.ParseBios([0, 0, 0, 0]).Count == 0);
using (var pixel = new Bitmap(3, 1))
{
    void Fill() { pixel.SetPixel(0, 0, Color.White); pixel.SetPixel(1, 0, Color.FromArgb(40, 40, 40)); pixel.SetPixel(2, 0, Color.FromArgb(0, 9, 9, 9)); }
    Fill();
    ScreenColor.Apply(pixel, 150, 100);
    Check("contrast and warm white", pixel.GetPixel(0, 0) == Color.FromArgb(255, 255, 209, 128) && pixel.GetPixel(1, 0) == Color.FromArgb(255, 0, 0, 0) && pixel.GetPixel(2, 0).A == 0);
    Fill();
    ScreenColor.Apply(pixel, 100, -100);
    Check("cool white", pixel.GetPixel(0, 0) is { B: 255, R: < 170 });
}
Check("chip values", ChipSensors.Temperature(0x5A0B0000) == 41 && ChipSensors.MemoryClock(54) == 1800
    && ChipSensors.CasLatency(0x16162A12) == 18 && ChipSensors.CasLatency(0) == null
    && ChipSensors.CoreClock(0x0890) == 3600 && ChipSensors.CoreClock(0) == null);
Check("RAM module temperature", ChipSensors.ModuleTemperature(0x80C2) == 40 && ChipSensors.ModuleTemperature(0xFFFF) == null && ChipSensors.ModuleTemperature(0) == null);
Check("fan speed", ChipSensors.FanSpeed(675) == 1000 && ChipSensors.FanSpeed(0xFFFF) == 0 && ChipSensors.FanSpeed(5) == null);
Check("CPU usage", BuiltInSensors.CpuUsage((100, 200), (175, 300)) == 25 && BuiltInSensors.CpuUsage((1, 2), (1, 2)) == null);
Check("missing readings are named", Sensors.Pick([.. entries.Where(e => !e.Label.StartsWith("DIMM"))]).Missing().SequenceEqual(["RAM temperature", "RAM CAS latency", "CPU busiest core"]));
const string testKey = @"SOFTWARE\L3DebloatTest";
using (var key = Registry.CurrentUser.CreateSubKey(testKey))
    for (int i = 0; i < entries.Count; i++)
    {
        key.SetValue($"Sensor{i}", entries[i].Sensor);
        key.SetValue($"Label{i}", entries[i].Label);
        key.SetValue($"Value{i}", entries[i].Value);
        key.SetValue($"ValueRaw{i}", entries[i].Raw);
    }
Check("registry reader", Sensors.ReadRegistry(testKey).ToHashSet().SetEquals(entries));
Registry.CurrentUser.DeleteSubKey(testKey);
Check("no HWiNFO key is safe", Sensors.ReadRegistry(testKey).Count == 0);
var sensors = new Sensors();
var start = new DateTime(2026, 1, 1);
Check("stopped HWiNFO is noticed", sensors.Accept([], start) == null && sensors.Accept([.. entries], start) != null
    && sensors.Accept([.. entries], start.AddSeconds(29)) != null && sensors.Accept([.. entries], start.AddSeconds(31)) == null);

foreach (var (content, light) in new[] { (Content.Stats, true), (Content.Stats, false), (Content.StatsDetailed, true), (Content.StatsDetailed, false) })
{
    string name = $"{content}{(light ? "Light" : "Dark")}";
    using var background = StatsTheme.Background(content, light);
    using var numbers = StatsTheme.DrawNumbers(picked, content, light);
    Check($"{name} theme", background.Width == 1920 && background.Height == 480 && numbers.Size == background.Size && numbers.GetPixel(5, 5).A == 0
        && background.GetPixel(470, 440).R > 128 == light && background.GetPixel(30, 300).R > 128 == light);
    if (args is not ["render", var folder]) continue;
    using (var g = Graphics.FromImage(background)) g.DrawImage(numbers, 0, 0, 1920, 480);
    background.Save(Path.Combine(folder, $"render-{name}.png"));
    if (content != Content.StatsDetailed) continue;
    using var panel = new MiniPanel(picked, light);
    using var shot = new Bitmap(panel.Width, panel.Height);
    panel.DrawToBitmap(shot, new Rectangle(Point.Empty, panel.Size));
    shot.Save(Path.Combine(folder, $"render-panel{(light ? "Light" : "Dark")}.png"));
}

// The stop lights: the colour of each temperature and usage, just below, at and above every switch point.
foreach (bool light in new[] { true, false })
{
    string Lights(double? cpu, double? gpu, double? ram, double? cpuUsage, double? gpuUsage, double? ramUsage)
    {
        using var numbers = StatsTheme.DrawNumbers(new Readings(CpuTemp: cpu, GpuTemp: gpu, RamTemp: ram, CpuUsage: cpuUsage, GpuUsage: gpuUsage, RamUsage: ramUsage), Content.StatsDetailed, light);
        return string.Concat(new[] { (41, 345), (710, 957), (1266, 1570), (359, 663), (971, 1218), (1584, 1888) }.Select(card =>
        {
            for (int y = 120; y < 205; y += 3)
                for (int x = card.Item1; x < card.Item2; x++)
                    if (numbers.GetPixel(x, y) is { A: 255 } p && Math.Max(p.R, p.G) - p.B > 60) return p.R < 100 ? 'G' : p.G > 100 ? 'Y' : 'R';
            return '-';
        }));
    }
    Check($"stop lights {(light ? "light" : "dark")}", Lights(69.4, 69.4, 49.4, 49.4, 49.4, 69.4) == "GGGGGG" && Lights(69.5, 69.5, 49.5, 49.5, 49.5, 69.5) == "YYYYYY"
        && Lights(84.4, 79.4, 59.4, 84.4, 84.4, 89.4) == "YYYYYY" && Lights(84.5, 79.5, 59.5, 84.5, 100, 89.5) == "RRRRYR"
        && Lights(null, null, null, null, null, null) == "------" && Lights(90, 40, null, 10, 60, 95) == "RG-GYR"
        && Lights(40, 40, 40, 0, 0.4, 0) == "GGGG-G" && Lights(40, 40, 40, 0, 0.5, 0) == "GGGGGG");
}

// Start with Windows: the task must be valid, never time out, and only run a program that others can't replace.
var task = System.Xml.Linq.XDocument.Parse(Autostart.Xml(@"C:\Program Files\A & B\L3Debloat.exe", "S-1-5-21-1"));
string TaskValue(string name) => task.Descendants().Last(e => e.Name.LocalName == name).Value;
Check("start with Windows task", TaskValue("Command") == @"C:\Program Files\A & B\L3Debloat.exe" && TaskValue("Arguments") == "--tray" && TaskValue("RunLevel") == "HighestAvailable" && TaskValue("ExecutionTimeLimit") == "PT0S");
string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
Check("start with Windows needs an installed copy", Autostart.IsInstalled(programs + @"\L3 Debloat\") && !Autostart.IsInstalled(programs + @" fake\L3 Debloat\") && !Autostart.IsInstalled(AppContext.BaseDirectory));

// The X only hides the window, so the screen keeps its numbers. Exit on the tray menu, Windows shutting down and Task Manager really close it.
Check("the X hides the window, Exit closes it", MainForm.HidesOnClose(CloseReason.UserClosing, exiting: false) && !MainForm.HidesOnClose(CloseReason.UserClosing, exiting: true)
    && !MainForm.HidesOnClose(CloseReason.WindowsShutDown, exiting: false) && !MainForm.HidesOnClose(CloseReason.TaskManagerClosing, exiting: false) && !MainForm.HidesOnClose(CloseReason.ApplicationExitCall, exiting: false));

// Every built-in theme must draw whatever it can be given: nothing, zeros, ordinary numbers and everything at its top.
Readings[] samples =
[
    new(), picked,
    new(GpuTemp: 0, GpuUsage: 0, GpuPower: 0, RamTemp: 0, RamUsage: 0, RamUsed: 0, RamFree: 64, CpuTemp: 0, CpuUsage: 0, CpuPower: 0),
    new(GpuTemp: 100, GpuUsage: 100, GpuPower: 600, RamTemp: 100, RamUsage: 100, RamUsed: 64, RamFree: 0, CpuTemp: 100, CpuUsage: 100, CpuPower: 250),
];
string[] packs = ThemePack.Names();
if (packs.Length == 0) Console.WriteLine("SKIP  built-in themes (none in the themes folder)");
else
{
    var broken = new List<string>();
    var tooBig = new List<string>(); // sent as whole pictures, because their numbers and meters are more than the overlay takes
    foreach (string name in packs)
    {
        try
        {
            using var pack = new ThemePack(name);
            if (pack.Background.Size != new Size(1920, 480)) broken.Add($"{name}: background is {pack.Background.Size}");
            for (int i = 0; i < samples.Length; i++)
            {
                using var numbers = pack.DrawReadings(samples[i]);
                if (numbers.Size != pack.Background.Size) broken.Add($"{name}: numbers are {numbers.Size}");
                if (i == 1 && args is ["render", var folder])
                {
                    using var whole = new Bitmap(pack.Background);
                    using (var g = Graphics.FromImage(whole)) g.DrawImage(numbers, new Rectangle(0, 0, 1920, 480), 0, 0, 1920, 480, GraphicsUnit.Pixel);
                    whole.Save(Path.Combine(folder, $"render-theme-{name}.png"));
                }
                if (i != 3) continue;
                using var png = new MemoryStream();
                numbers.RotateFlip(RotateFlipType.Rotate90FlipNone);
                numbers.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                if (png.Length > ScreenDriver.MaxImageBytes) tooBig.Add($"{name} ({png.Length / 1024} KB)");
            }
        }
        catch (Exception e) { broken.Add($"{name}: {e.GetType().Name} {e.Message}"); }
    }
    foreach (string line in broken) Console.WriteLine($"      {line}");
    Check($"{packs.Length} built-in themes draw every sample", broken.Count == 0);
    Console.WriteLine($"      whole-picture themes at full readings: {(tooBig.Count == 0 ? "none" : string.Join(", ", tooBig))}");
}

Console.WriteLine(failed == 0 ? "All passed" : $"{failed} failed");
return failed;

static int ReadSensors(string report)
{
    using var file = new StreamWriter(report) { AutoFlush = true };
    try
    {
        using var builtIn = new BuiltInSensors();
        using var chips = new ChipSensors();
        for (int i = 0; i < 10; i++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var readings = chips.Read();
            file.WriteLine($"{DateTime.Now:HH:mm:ss} {watch.ElapsedMilliseconds} ms {chips.Problem} {builtIn.Read().FilledFrom(readings)}");
            Thread.Sleep(1000);
        }
        return 0;
    }
    catch (Exception e) { file.WriteLine(e); return 1; }
}

static int CutOff()
{
    if (UsbDevice.TryOpen(ScreenDriver.InterfaceGuid, ScreenDriver.Vid, ScreenDriver.Pid, 2000, 1000, out var usb) is var result && usb == null)
    {
        Console.WriteLine($"Screen: {result}");
        return 1;
    }
    Console.WriteLine($"Screen: {new ScreenDriver(usb).GetVersion()}");
    // The first 1024 of 100,000 picture bytes.
    usb.Write(ScreenDriver.BuildPacket(0x66, [0, 1, 0x86, 0xA0], new byte[1024], (uint)Environment.TickCount64));
    usb.Dispose();
    var clock = System.Diagnostics.Stopwatch.StartNew();
    string last = "";
    using (new Worker(Settings.Load(), s =>
    {
        if (s.Screen != last) Console.WriteLine($"{clock.Elapsed.TotalSeconds:F1} s: {last = s.Screen}");
    })) Thread.Sleep(20000);
    bool back = last.StartsWith("Connected (");
    Console.WriteLine(back ? "PASS  the screen came back" : "FAIL  the screen didn't come back");
    return back ? 0 : 1;
}

static int Hardware()
{
    if (UsbDevice.TryOpen(ScreenDriver.InterfaceGuid, ScreenDriver.Vid, ScreenDriver.Pid, 2000, 500, out var usb) is var screenResult && usb != null)
    {
        using var screen = new ScreenDriver(usb);
        Console.WriteLine($"Screen: {screen.GetVersion()}");
        using var card = new Bitmap(1920, 480);
        using (var g = Graphics.FromImage(card))
        {
            g.Clear(Color.DarkBlue);
            g.FillRectangle(Brushes.Orange, 0, 0, 120, 120);
            using var font = new Font("Segoe UI", 90);
            g.DrawString("L3 Debloat: orange is top left", font, Brushes.White, 100, 150);
        }
        screen.Prepare();
        screen.SetBrightness(100);
        screen.SetOrientation(Orientation.Landscape);
        screen.ShowJpeg(ScreenDriver.RenderJpeg(card, Orientation.Landscape));
        Console.WriteLine($"Screen after picture: {screen.GetVersion()}");
        Thread.Sleep(5000);
        using var background = StatsTheme.Background(Content.StatsDetailed, light: false);
        screen.ShowJpeg(ScreenDriver.RenderJpeg(background, Orientation.Landscape));
        using var live = new BuiltInSensors();
        for (int i = 0; i < 10; i++)
        {
            var readings = live.Read();
            using var numbers = StatsTheme.DrawNumbers(readings, Content.StatsDetailed, light: false);
            screen.ShowOverlay(ScreenDriver.RenderOverlay(numbers));
            Console.WriteLine($"Stats: {readings}");
            Thread.Sleep(1000);
        }
    }
    else Console.WriteLine($"Screen: {screenResult}");

    var ringResult = UsbDevice.TryOpen(FanDriver.InterfaceGuid, RingDriver.Vid, RingDriver.Pid, 1000, 50, out var ringUsb);
    Console.WriteLine($"Ring: {ringResult}");
    if (ringUsb != null)
    {
        using var ring = new RingDriver(ringUsb);
        ring.TurnOff();
        Console.WriteLine("Ring: off sent");
    }
    var dongle = UsbDevice.TryOpen(FanDriver.InterfaceGuid, FanDriver.Vid, FanDriver.SenderPid, 1000, 50, out var sender);
    Console.WriteLine($"Fan dongle: {dongle}");
    sender?.Dispose();
    return 0;
}

static class Vendor
{
    public const string Dll = @"C:\Program Files\Lian-Li\L-Connect 3\yuz.dll";
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint TuzDec(byte[] code, int codeLength, int outputLength, byte[] output);
}

/// <summary>Answers the first few commands, then goes silent.</summary>
sealed class PretendScreen : IUsbPipes
{
    public int Answers, Writes;
    public byte[]? Leftover;
    readonly Queue<byte[]> _replies = new();
    public int Unread => _replies.Count;

    public void Write(byte[] data)
    {
        if (Leftover != null) _replies.Enqueue(Leftover);
        Leftover = null;
        if (Writes++ >= Answers) return;
        using var des = DES.Create();
        des.Key = "slv3tuzx"u8.ToArray();
        _replies.Enqueue([des.DecryptCbc(data.AsSpan(0, 504), des.Key)[0]]);
    }

    public byte[] Read(int size) => _replies.TryDequeue(out var reply) ? reply : [];
    public void Dispose() { }
}
