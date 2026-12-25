// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace L3Debloat;

/// <summary>Everything the app shows. Null means there is no reading. Clocks are in MHz, memory in GB.</summary>
public sealed record Readings(
    double? GpuTemp = null, double? GpuUsage = null, double? GpuPower = null, double? GpuFan = null, double? GpuClock = null, double? GpuMemoryClock = null,
    double? RamTemp = null, double? RamUsage = null, double? RamUsed = null, double? RamFree = null, double? RamClock = null, double? RamVoltage = null,
    double? CpuTemp = null, double? CpuUsage = null, double? CpuPower = null, double? CpuFan = null, double? CpuClock = null, double? CpuVoltage = null)
{
    /// <summary>These readings, with the gaps filled from another source.</summary>
    public Readings FilledFrom(Readings? o) => o == null ? this : new(
        GpuTemp ?? o.GpuTemp, GpuUsage ?? o.GpuUsage, GpuPower ?? o.GpuPower, GpuFan ?? o.GpuFan, GpuClock ?? o.GpuClock, GpuMemoryClock ?? o.GpuMemoryClock,
        RamTemp ?? o.RamTemp, RamUsage ?? o.RamUsage, RamUsed ?? o.RamUsed, RamFree ?? o.RamFree, RamClock ?? o.RamClock, RamVoltage ?? o.RamVoltage,
        CpuTemp ?? o.CpuTemp, CpuUsage ?? o.CpuUsage, CpuPower ?? o.CpuPower, CpuFan ?? o.CpuFan, CpuClock ?? o.CpuClock, CpuVoltage ?? o.CpuVoltage);

    public IEnumerable<string> Missing() =>
        new (string Name, double? Value)[]
        {
            ("GPU temperature", GpuTemp), ("GPU usage", GpuUsage), ("GPU power", GpuPower), ("GPU fan", GpuFan), ("GPU clock", GpuClock), ("GPU memory clock", GpuMemoryClock),
            ("RAM temperature", RamTemp), ("RAM usage", RamUsage), ("RAM used", RamUsed), ("RAM free", RamFree), ("RAM clock", RamClock), ("RAM voltage", RamVoltage),
            ("CPU temperature", CpuTemp), ("CPU usage", CpuUsage), ("CPU power", CpuPower), ("CPU fan", CpuFan), ("CPU clock", CpuClock), ("CPU voltage", CpuVoltage),
        }.Where(r => r.Value == null).Select(r => r.Name);
}

public sealed record SensorEntry(string Sensor, string Label, string Value, string Raw);

/// <summary>Reads the values HWiNFO writes to the registry for readings ticked "Report value in Gadget".</summary>
public sealed partial class Sensors
{
    const string KeyPath = @"SOFTWARE\HWiNFO64\VSB";
    static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(30);

    List<SensorEntry> _last = [];
    DateTime _changed;

    /// <summary>Null when HWiNFO isn't reporting, or its values have stopped changing.</summary>
    public Readings? Read() => Accept(ReadRegistry(KeyPath), DateTime.UtcNow);

    public Readings? Accept(List<SensorEntry> entries, DateTime now)
    {
        if (!entries.SequenceEqual(_last))
        {
            _last = entries;
            _changed = now;
        }
        return entries.Count == 0 || now - _changed > StaleAfter ? null : Pick(entries);
    }

    public static List<SensorEntry> ReadRegistry(string path)
    {
        var entries = new List<SensorEntry>();
        using var key = Registry.CurrentUser.OpenSubKey(path) ?? Registry.LocalMachine.OpenSubKey(path);
        if (key == null) return entries;
        foreach (var name in key.GetValueNames())
        {
            if (!name.StartsWith("Label", StringComparison.Ordinal)) continue;
            string index = name[5..];
            string Text(string field) => key.GetValue(field + index) as string ?? "";
            entries.Add(new SensorEntry(Text("Sensor"), Text("Label"), Text("Value"), Text("ValueRaw")));
        }
        return entries;
    }

    public static Readings Pick(IReadOnlyList<SensorEntry> entries)
    {
        double? First(string unit, params string[] labels) =>
            labels.SelectMany(l => entries.Where(e => e.Label.Trim() == l)).Select(e => Number(e, unit)).FirstOrDefault(v => v != null);
        // Several modules, fans or cores can report the same thing: the highest one is shown.
        double? Highest(string unit, Func<SensorEntry, bool> wanted) => entries.Where(wanted).Select(e => Number(e, unit)).Max();
        bool Module(SensorEntry e) => $"{e.Sensor} {e.Label}" is var s && (s.Contains("DIMM") || s.Contains("DRAM")) && !s.Contains("GPU");

        return new Readings(
            GpuTemp: First("C", "GPU Temperature"),
            GpuUsage: First("%", "GPU Core Load", "GPU Utilization"),
            GpuPower: First("W", "GPU Power", "Total Graphics Power (TGP)"),
            GpuFan: Highest("RPM", e => e.Label.StartsWith("GPU Fan", StringComparison.Ordinal)),
            GpuClock: First("MHz", "GPU Clock", "GPU Front End Clock"),
            GpuMemoryClock: First("MHz", "GPU Memory Clock"),
            RamTemp: Highest("C", Module),
            RamUsage: First("%", "Physical Memory Load"),
            RamUsed: First("MB", "Physical Memory Used") / 1024,
            RamFree: First("MB", "Physical Memory Available") / 1024,
            RamClock: First("MHz", "Memory Clock"),
            RamVoltage: First("V", "DRAM", "DRAM Voltage"),
            CpuTemp: First("C", "CPU (Tctl/Tdie)", "CPU Package"),
            CpuUsage: First("%", "Total CPU Usage"),
            CpuPower: First("W", "CPU Package Power"),
            CpuFan: First("RPM", "CPU", "CPU Fan", "CPU_FAN"),
            CpuClock: Highest("MHz", e => CoreClock().IsMatch(e.Label)) ?? First("MHz", "Core Clocks (avg)", "Core Clocks"),
            CpuVoltage: First("V", "CPU Core Voltage (SVI2 TFN)", "CPU Core Voltage (SVI3 TFN)", "Vcore"));
    }

    [GeneratedRegex(@"^(P-core |E-core |Core )\d+ Clock\b")]
    private static partial Regex CoreClock();

    /// <summary>The entry's number if it has the wanted unit. Windows' region decides whether HWiNFO writes "45.5" or "45,5".</summary>
    static double? Number(SensorEntry entry, string unit)
    {
        string shown = entry.Value.Trim();
        bool fahrenheit = unit == "C" && shown.EndsWith('F');
        if (!shown.EndsWith(unit, StringComparison.Ordinal) && !fahrenheit) return null;
        if (!double.TryParse(entry.Raw.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return null;
        return fahrenheit ? (value - 32) / 1.8 : value;
    }
}
