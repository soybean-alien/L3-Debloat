// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace L3Debloat;

/// <summary>
/// The readings Windows doesn't give, read from the chips through PawnIO: CPU temperature, power, clock and fan,
/// and RAM temperature, clock and CAS latency. Only reads; no setting of any chip is changed.
/// Known chips only: Ryzen 3000 and 5000 desktop processors, DDR4, and the IT8688E on Gigabyte boards.
/// </summary>
public sealed class ChipSensors : IDisposable
{
    const ulong PState = 0xC0010293, PowerUnit = 0xC0010299, PackageEnergy = 0xC001029B;
    const ulong TemperatureRegister = 0x59800, MemoryClockRegister = 0x50200, MemoryTimingRegister = 0x50204;
    static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(900);

    // The names other monitoring programs also use, so that only one of them talks to a chip at a time.
    readonly Mutex? _pciLock = Lock("Access_PCI"), _smbusLock = Lock("Access_SMBUS.HTP.Method"), _isaLock = Lock("Access_ISABUS.HTP.Method");

    PawnIo? _cpu, _smbus, _board;
    bool _opened;
    ulong[] _modules = []; // addresses of the RAM modules' temperature sensors
    ulong _monitor; // the monitoring chip's address port, or zero
    int _searches; // for the monitoring chip
    double? _fan;
    int _fanMisses; // in a row
    (ulong Energy, long Time)? _lastEnergy;
    Readings _last = new();
    long _lastTime;

    /// <summary>Why readings are missing, in words for the user; null when there is nothing to do about it.</summary>
    public string? Problem { get; private set; }

    public Readings Read()
    {
        if (!_opened) Open();
        if (_cpu == null || (_lastTime != 0 && Stopwatch.GetElapsedTime(_lastTime) < Interval)) return _last;
        _lastTime = Stopwatch.GetTimestamp();

        var r = new Readings(CpuPower: ReadPower(), CpuClock: ReadClock());
        Locked(_pciLock, () => r = r with
        {
            CpuTemp = _cpu.Call("ioctl_read_smn", TemperatureRegister) is ulong t ? Temperature((uint)t) : null,
            RamClock = _cpu.Call("ioctl_read_smn", MemoryClockRegister) is ulong m ? MemoryClock((uint)m) : null,
            RamLatency = _cpu.Call("ioctl_read_smn", MemoryTimingRegister) is ulong l ? CasLatency((uint)l) : null,
        });
        Locked(_smbusLock, () => r = r with { RamTemp = _modules.Select(ReadModule).Max() });
        // A program that ignores the lock can spoil a search (1 of 12 starts, measured 12/27/2026), so one failure doesn't mean there is no chip.
        if (_board != null && _monitor == 0 && _searches++ < 10) Locked(_isaLock, FindMonitor);
        double? fan = null;
        if (_monitor != 0) Locked(_isaLock, () => fan = ReadFan());
        _fanMisses = fan == null ? _fanMisses + 1 : 0;
        if (fan != null || _fanMisses > 5) _fan = fan; // a short miss keeps the last speed
        return _last = r with { CpuFan = _fan };
    }

    void Open()
    {
        _opened = true;
        if (!IsKnownProcessor()) return;
        try
        {
            _cpu = PawnIo.Load("AMDFamily17");
            _smbus = PawnIo.Load("SmbusPIIX4");
            _board = PawnIo.Load("LpcIO");
        }
        catch (DriverException e)
        {
            Problem = e.NotInstalled ? @"For the rest, run drivers\PawnIO_setup.exe, then restart L3 Debloat"
                : e.AccessDenied ? "For the rest, run L3 Debloat as administrator" : e.Message;
        }
        catch (IOException) { Problem = "The drivers folder is missing"; }

        if (_smbus != null) Locked(_smbusLock, () => _modules = [.. Enumerable.Range(0x18, 8).Select(a => (ulong)a).Where(a => ReadModule(a) != null)]);
    }

    static bool IsKnownProcessor()
    {
        if (!X86Base.IsSupported) return false;
        var (_, b, _, _) = X86Base.CpuId(0, 0);
        var (a, _, _, _) = X86Base.CpuId(1, 0);
        int family = (a >> 8 & 15) + (a >> 20 & 255), model = (a >> 4 & 15) | (a >> 12 & 0xF0);
        return b == 0x68747541 /* "Auth"enticAMD */ && (family, model) is (0x17, 0x71) or (0x19, 0x21);
    }

    public static double Temperature(uint register)
    {
        bool shifted = (register & 0x80000) != 0 || (register & 0x30000) == 0x30000; // this range starts at -49 °C
        return (register >> 21) * 0.125 - (shifted ? 49 : 0);
    }

    public static double MemoryClock(uint register) => (register & 0x7F) * 100 / 3.0;

    public static double? CasLatency(uint register) => (register & 0x3F) is > 0 and var clocks ? clocks : null;

    public static double? CoreClock(uint register) => (register >> 8 & 0x3F) is > 0 and var divider ? (register & 0xFF) * 200.0 / divider : null;

    /// <summary>A module's temperature as the bus delivers it: high byte first.</summary>
    public static double? ModuleTemperature(ushort word)
    {
        int value = (word & 0xFF) << 8 | word >> 8;
        double celsius = (value & 0xFFF) / 16.0;
        return (value & 0x1000) == 0 && celsius is > 0 and < 125 ? celsius : null;
    }

    public static double? FanSpeed(int count) => count is 0xFFFF or 0 ? 0 : count > 0x3F ? 1.35e6 / (count * 2) : null;

    double? ReadPower()
    {
        if (_cpu!.Call("ioctl_read_msr", PackageEnergy) is not ulong energy || _cpu.Call("ioctl_read_msr", PowerUnit) is not ulong unit) return null;
        var last = _lastEnergy;
        long now = Stopwatch.GetTimestamp();
        _lastEnergy = (energy, now);
        if (last == null) return null;
        uint used = (uint)energy - (uint)last.Value.Energy; // the counter wraps at 32 bits
        return used * Math.Pow(0.5, unit >> 8 & 0x1F) / Stopwatch.GetElapsedTime(last.Value.Time, now).TotalSeconds;
    }

    /// <summary>The fastest core. A core only tells its own clock, so this thread visits each one.</summary>
    double? ReadClock()
    {
        double? fastest = null;
        Thread.BeginThreadAffinity();
        var thread = GetCurrentThread();
        UIntPtr before = SetThreadAffinityMask(thread, 1);
        for (int i = 0; i < Math.Min(Environment.ProcessorCount, 64); i++)
        {
            if (SetThreadAffinityMask(thread, (UIntPtr)(1UL << i)) == 0) continue;
            if (_cpu!.Call("ioctl_read_msr", PState) is ulong state && CoreClock((uint)state) is double clock) fastest = Math.Max(fastest ?? 0, clock);
        }
        if (before != 0) SetThreadAffinityMask(thread, before);
        Thread.EndThreadAffinity();
        return fastest;
    }

    double? ReadModule(ulong address) =>
        _smbus!.Call("ioctl_smbus_xfer", address, 1 /* read */, 5 /* temperature */, 3 /* a word */) is ulong word ? ModuleTemperature((ushort)word) : null;

    void FindMonitor()
    {
        const ulong index = 0x2E;
        if (_board!.Call("ioctl_select_slot", 0) == null) return;
        foreach (ulong key in new ulong[] { 0x87, 0x01, 0x55, 0x55 }) _board.Call("ioctl_pio_outb", index, key); // opens its settings
        try
        {
            if (_board.Call("ioctl_superio_inw", 0x20) != 0x8688 || _board.Call("ioctl_find_bars") == null) return;
            _board.Call("ioctl_superio_outb", 0x07, 4); // the part with the sensors
            // Read twice, because a spoiled address would be kept.
            if (_board.Call("ioctl_superio_inw", 0x60) is ulong port and >= 0x100 and < 0xFFF8 && _board.Call("ioctl_superio_inw", 0x60) == port) _monitor = port + 5;
        }
        finally { _board.Call("ioctl_superio_outb", 0x02, 0x02); } // closes them
    }

    double? ReadMonitor(ulong register) =>
        _board!.Call("ioctl_pio_outb", _monitor, register) == null ? null : _board.Call("ioctl_pio_inb", _monitor + 1);

    /// <summary>Tries again when another program spoiled the reading.</summary>
    double? ReadFan()
    {
        for (int i = 0; i < 3; i++)
            if (ReadMonitor(0x0D) is double low && ReadMonitor(0x18) is double high && FanSpeed((int)high << 8 | (int)low) is double speed) return speed;
        return null;
    }

    static Mutex? Lock(string name)
    {
        try { return new Mutex(false, @"Global\" + name); }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>Skips the reading if another program keeps the chip busy.</summary>
    static void Locked(Mutex? mutex, Action read)
    {
        if (mutex == null) return;
        try { if (!mutex.WaitOne(200)) return; }
        catch (AbandonedMutexException) { } // its owner closed without releasing it; it is ours now
        try { read(); }
        finally { mutex.ReleaseMutex(); }
    }

    public void Dispose()
    {
        _cpu?.Dispose();
        _smbus?.Dispose();
        _board?.Dispose();
        _pciLock?.Dispose();
        _smbusLock?.Dispose();
        _isaLock?.Dispose();
    }

    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")]
    static extern UIntPtr SetThreadAffinityMask(IntPtr thread, UIntPtr mask);
}
