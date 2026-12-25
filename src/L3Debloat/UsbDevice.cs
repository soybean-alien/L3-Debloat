// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace L3Debloat;

public enum OpenResult { Opened, NotFound, InUse }

/// <summary>What a driver needs from its USB device; the tests put a pretend screen behind it.</summary>
public interface IUsbPipes : IDisposable
{
    void Write(byte[] data);
    byte[] Read(int size);
}

/// <summary>One WinUSB device: write to endpoint 0x01, read from endpoint 0x81. Not thread-safe.</summary>
public sealed class UsbDevice : IUsbPipes
{
    const byte OutPipe = 0x01, InPipe = 0x81;

    readonly SafeFileHandle _file;
    readonly IntPtr _usb;

    UsbDevice(SafeFileHandle file, IntPtr usb, uint writeTimeoutMs, uint readTimeoutMs)
    {
        _file = file;
        _usb = usb;
        WinUsb_SetPipePolicy(_usb, OutPipe, PipeTransferTimeout, 4, ref writeTimeoutMs);
        WinUsb_SetPipePolicy(_usb, InPipe, PipeTransferTimeout, 4, ref readTimeoutMs);
    }

    /// <summary>Opens the first present device with this interface GUID and VID/PID.</summary>
    public static OpenResult TryOpen(Guid interfaceGuid, int vid, int pid, uint writeTimeoutMs, uint readTimeoutMs, out UsbDevice? device)
    {
        device = null;
        string? path = FindPath(interfaceGuid, $"vid_{vid:x4}&pid_{pid:x4}");
        if (path == null) return OpenResult.NotFound;

        var file = OpenFile(path);
        if (file.IsInvalid || !WinUsb_Initialize(file, out var usb))
        {
            file.Dispose();
            return OpenResult.InUse; // WinUSB allows one owner at a time
        }
        device = new UsbDevice(file, usb, writeTimeoutMs, readTimeoutMs);
        device.Drain();
        return OpenResult.Opened;
    }

    /// <summary>One try only. After a failure the caller closes the device: writing on into a half-sent packet confuses the screen.</summary>
    public void Write(byte[] data)
    {
        if (!WinUsb_WritePipe(_usb, OutPipe, data, (uint)data.Length, out uint sent, IntPtr.Zero) || sent != data.Length)
            throw new IOException($"USB write failed (error {Marshal.GetLastWin32Error()}, {sent} of {data.Length} bytes).");
    }

    /// <summary>Reads one transfer of up to <paramref name="size"/> bytes. Empty if nothing arrived in time.</summary>
    public byte[] Read(int size)
    {
        var buffer = new byte[size];
        for (int i = 0; i < 8; i++)
        {
            if (!WinUsb_ReadPipe(_usb, InPipe, buffer, (uint)size, out uint got, IntPtr.Zero)) return [];
            if (got > 0) return buffer[..(int)got]; // an empty packet only marks the end of the reply before it
        }
        return [];
    }

    /// <summary>Throws away replies left over from an earlier program or command.</summary>
    public void Drain()
    {
        for (int i = 0; i < 256 && Read(512).Length > 0; i++) { }
    }

    public void Dispose()
    {
        if (_file.IsClosed) return;
        WinUsb_Free(_usb);
        _file.Dispose();
    }

    internal static SafeFileHandle OpenFile(string path) =>
        CreateFile(path, GenericReadWrite, ShareReadWrite, IntPtr.Zero, OpenExisting, FlagOverlapped, IntPtr.Zero);

    internal static string? FindPath(Guid guid, string hardwareId)
    {
        IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, PresentInterfaces);
        if (set == new IntPtr(-1)) return null;
        try
        {
            var data = new InterfaceData { Size = Marshal.SizeOf<InterfaceData>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data); i++)
            {
                SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out int size, IntPtr.Zero);
                IntPtr detail = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6); // cbSize of the W struct
                    if (!SetupDiGetDeviceInterfaceDetail(set, ref data, detail, size, out _, IntPtr.Zero)) continue;
                    string path = Marshal.PtrToStringUni(detail + 4)!;
                    if (path.Contains(hardwareId, StringComparison.OrdinalIgnoreCase)) return path;
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
            return null;
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
    }

    const uint PresentInterfaces = 0x2 | 0x10;
    const uint GenericReadWrite = 0xC0000000, ShareReadWrite = 3, OpenExisting = 3, FlagOverlapped = 0x40000000;
    const uint PipeTransferTimeout = 3;

    [StructLayout(LayoutKind.Sequential)]
    struct InterfaceData
    {
        public int Size;
        public Guid Class;
        public int Flags;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, uint flags);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, uint index, ref InterfaceData data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int required, IntPtr info);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    [DllImport("winusb.dll", SetLastError = true)]
    static extern bool WinUsb_Initialize(SafeFileHandle file, out IntPtr usb);
    [DllImport("winusb.dll")]
    static extern bool WinUsb_Free(IntPtr usb);
    [DllImport("winusb.dll")]
    static extern bool WinUsb_SetPipePolicy(IntPtr usb, byte pipe, uint policy, uint length, ref uint value);
    [DllImport("winusb.dll", SetLastError = true)]
    static extern bool WinUsb_WritePipe(IntPtr usb, byte pipe, byte[] buffer, uint length, out uint sent, IntPtr overlapped);
    [DllImport("winusb.dll", SetLastError = true)]
    static extern bool WinUsb_ReadPipe(IntPtr usb, byte pipe, byte[] buffer, uint length, out uint got, IntPtr overlapped);
}
