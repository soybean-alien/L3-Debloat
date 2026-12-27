// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Runtime.InteropServices;

// The app runs as administrator, so it only loads Windows' own copies of the libraries it calls, NVIDIA's included.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace L3Debloat;

/// <summary>The readings that need no extra driver or administrator rights: the GPU's from the NVIDIA driver,
/// CPU usage and RAM amounts from Windows.</summary>
public sealed class BuiltInSensors : IDisposable
{
    const int GraphicsClock = 0;
    const double MB = 1 << 20;

    IntPtr _gpu; // zero while the NVIDIA driver isn't open
    readonly ulong[] _gpuMemory = new ulong[3]; // total, free and used bytes
    (long Idle, long Total)? _lastCpu;
    (long Idle, long Total)[]? _lastCores;

    public Readings Read()
    {
        var memory = new MemoryStatus { Size = (uint)Marshal.SizeOf<MemoryStatus>() };
        bool ram = GlobalMemoryStatusEx(ref memory);
        double total = memory.Total / MB / 1024, free = memory.Available / MB / 1024;
        return ReadGpu() with
        {
            CpuUsage = ReadCpuUsage(),
            CpuBusiest = ReadBusiestCore(),
            RamUsage = ram ? (total - free) / total * 100 : null,
            RamUsed = ram ? total - free : null,
            RamFree = ram ? free : null,
        };
    }

    Readings ReadGpu()
    {
        try
        {
            if (_gpu == IntPtr.Zero)
            {
                if (nvmlInit_v2() != 0) return new Readings();
                if (nvmlDeviceGetHandleByIndex_v2(0, out _gpu) != 0) _gpu = IntPtr.Zero;
            }
            if (_gpu == IntPtr.Zero || nvmlDeviceGetTemperature(_gpu, 0, out uint temp) != 0)
            {
                Close(); // the driver was updated or restarted: open it again next time
                return new Readings();
            }
            return new Readings(
                GpuTemp: temp,
                GpuUsage: nvmlDeviceGetUtilizationRates(_gpu, out var usage) == 0 ? usage.Gpu : null,
                GpuPower: nvmlDeviceGetPowerUsage(_gpu, out uint milliwatts) == 0 ? milliwatts / 1000.0 : null,
                GpuFan: FastestFan(),
                GpuClock: nvmlDeviceGetClockInfo(_gpu, GraphicsClock, out uint clock) == 0 ? clock : null,
                GpuMemoryUsed: nvmlDeviceGetMemoryInfo(_gpu, _gpuMemory) == 0 ? _gpuMemory[2] / MB / 1024 : null);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return new Readings(); } // no NVIDIA driver, or a very old one
    }

    /// <summary>The card's fixed details; null without an NVIDIA card.</summary>
    public static List<(string Name, string Value)>? DescribeGpu()
    {
        try
        {
            if (nvmlInit_v2() != 0) return null;
            try
            {
                if (nvmlDeviceGetHandleByIndex_v2(0, out var gpu) != 0) return null;
                string Text(Func<IntPtr, byte[], uint, int> read)
                {
                    var buffer = new byte[96];
                    string text = read(gpu, buffer, 96) == 0 ? System.Text.Encoding.ASCII.GetString(buffer).Split('\0')[0] : "";
                    return text is "" or "0" ? "Not reported" : text;
                }
                var memory = new ulong[3];
                nvmlDeviceGetMemoryInfo(gpu, memory);
                nvmlDeviceGetNumGpuCores(gpu, out uint cores);
                nvmlDeviceGetMemoryBusWidth(gpu, out uint bus);
                nvmlDeviceGetMaxPcieLinkGeneration(gpu, out uint generation);
                nvmlDeviceGetCurrPcieLinkWidth(gpu, out uint lanes);
                nvmlDeviceGetPowerManagementDefaultLimit(gpu, out uint milliwatts);
                var pci = new byte[68];
                nvmlDeviceGetPciInfo_v3(gpu, pci);
                uint device = BitConverter.ToUInt32(pci, 28), board = BitConverter.ToUInt32(pci, 32);
                string name = board == 0x53121462 ? "MSI SUPRIM LIQUID SOC " : "";
                return
                [
                    ("Model", Text(nvmlDeviceGetName)),
                    ("Board", $"{name}{board & 0xFFFF:X4}:{board >> 16:X4}"),
                    ("Chip ID", $"{device & 0xFFFF:X4}:{device >> 16:X4}"),
                    ("Serial number", Text(nvmlDeviceGetSerial)),
                    ("VBIOS", Text(nvmlDeviceGetVbiosVersion)),
                    ("Driver", Text((_, buffer, size) => nvmlSystemGetDriverVersion(buffer, size))),
                    ("Memory", $"{memory[0] / MB / 1024:0.00} GB, {bus}-bit"),
                    ("Shader cores", $"{cores}"),
                    ("Slot link", $"PCIe {generation}.0 x{lanes}"),
                    ("Power limit", $"{milliwatts / 1000} W"),
                ];
            }
            finally { nvmlShutdown(); }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return null; }
    }

    double? FastestFan()
    {
        if (nvmlDeviceGetNumFans(_gpu, out uint count) != 0) return null;
        double? fastest = null;
        for (uint i = 0; i < count; i++)
        {
            var fan = new FanSpeed { Version = (uint)Marshal.SizeOf<FanSpeed>() | 1 << 24, Fan = i };
            try { if (nvmlDeviceGetFanSpeedRPM(_gpu, ref fan) == 0) fastest = Math.Max(fastest ?? 0, fan.Rpm); }
            catch (EntryPointNotFoundException) { return null; } // older drivers only give percent
        }
        return fastest;
    }

    double? ReadCpuUsage()
    {
        if (!GetSystemTimes(out long idle, out long kernel, out long user)) return null;
        var now = (Idle: idle, Total: kernel + user); // kernel time includes idle time
        var last = _lastCpu;
        _lastCpu = now;
        return last == null ? null : CpuUsage(last.Value, now);
    }

    /// <summary>The usage of the busiest thread of any core: one full core hardly shows in the usage of the whole processor.</summary>
    double? ReadBusiestCore()
    {
        const int performance = 8, size = 6; // per thread: idle, kernel and user time, then three values not used here
        var times = new long[Environment.ProcessorCount * size];
        if (NtQuerySystemInformation(performance, times, times.Length * sizeof(long), out int length) != 0) return null;
        var now = new (long Idle, long Total)[length / sizeof(long) / size];
        for (int i = 0; i < now.Length; i++) now[i] = (times[i * size], times[i * size + 1] + times[i * size + 2]); // kernel time includes idle time
        var last = _lastCores;
        _lastCores = now;
        return last == null ? null : last.Zip(now, CpuUsage).Max();
    }

    public static double? CpuUsage((long Idle, long Total) from, (long Idle, long Total) to) =>
        to.Total <= from.Total ? null : Math.Clamp(100.0 * (1 - (double)(to.Idle - from.Idle) / (to.Total - from.Total)), 0, 100);

    void Close()
    {
        nvmlShutdown();
        _gpu = IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_gpu != IntPtr.Zero) Close();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint Size, Load;
        public ulong Total, Available, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Utilization { public uint Gpu, Memory; }

    [StructLayout(LayoutKind.Sequential)]
    struct FanSpeed { public uint Version, Fan, Rpm; }

    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("ntdll.dll")]
    static extern int NtQuerySystemInformation(int kind, [Out] long[] info, int size, out int length);
    [DllImport("nvml.dll")]
    static extern int nvmlInit_v2();
    [DllImport("nvml.dll")]
    static extern int nvmlShutdown();
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint celsius);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization usage);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliwatts);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint megahertz);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetName(IntPtr device, byte[] text, uint size);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetSerial(IntPtr device, byte[] text, uint size);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetVbiosVersion(IntPtr device, byte[] text, uint size);
    [DllImport("nvml.dll")]
    static extern int nvmlSystemGetDriverVersion(byte[] text, uint size);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetMemoryInfo(IntPtr device, [Out] ulong[] bytes);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetNumGpuCores(IntPtr device, out uint cores);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetMemoryBusWidth(IntPtr device, out uint bits);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetMaxPcieLinkGeneration(IntPtr device, out uint generation);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetCurrPcieLinkWidth(IntPtr device, out uint lanes);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetPowerManagementDefaultLimit(IntPtr device, out uint milliwatts);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetPciInfo_v3(IntPtr device, [Out] byte[] info);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetNumFans(IntPtr device, out uint count);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetFanSpeedRPM(IntPtr device, ref FanSpeed speed);
}
