// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace L3Debloat;

/// <summary>One module running in the PawnIO driver. The driver only accepts modules signed by its author,
/// and only administrators can open it.</summary>
public sealed class PawnIo : IDisposable
{
    const uint LoadCode = 0xA1B22084, ExecuteCode = 0xA1B22104;
    const int NameLength = 32;

    readonly SafeFileHandle _driver;

    PawnIo(SafeFileHandle driver) => _driver = driver;

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "drivers");

    /// <summary>Throws IOException when the driver or module can't be used.</summary>
    public static PawnIo Load(string module)
    {
        byte[] code = File.ReadAllBytes(Path.Combine(Folder, module + ".bin"));
        var driver = CreateFile(@"\\?\GLOBALROOT\Device\PawnIO", 0xC0000000, 7, IntPtr.Zero, 3, 0, IntPtr.Zero);
        int error = Marshal.GetLastWin32Error();
        if (driver.IsInvalid) throw new DriverException(error);
        if (!DeviceIoControl(driver, LoadCode, code, code.Length, null, 0, out _, IntPtr.Zero))
        {
            error = Marshal.GetLastWin32Error();
            driver.Dispose();
            throw new DriverException(error);
        }
        return new PawnIo(driver);
    }

    /// <summary>Runs one of the module's functions. Null when it fails, for example because nothing answered.</summary>
    public ulong? Call(string function, params ulong[] input)
    {
        var request = new byte[NameLength + input.Length * 8];
        Encoding.ASCII.GetBytes(function, request);
        Buffer.BlockCopy(input, 0, request, NameLength, input.Length * 8);
        // Functions that return nothing refuse an output buffer.
        var reply = Returns(function) ? new byte[8] : null;
        if (!DeviceIoControl(_driver, ExecuteCode, request, request.Length, reply, reply?.Length ?? 0, out _, IntPtr.Zero)) return null;
        return reply == null ? 0 : BitConverter.ToUInt64(reply);
    }

    static bool Returns(string function) => function is not ("ioctl_select_slot" or "ioctl_find_bars" or "ioctl_pio_outb" or "ioctl_superio_outb");

    public void Dispose() => _driver.Dispose();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, byte[]? output, int outputSize, out int returned, IntPtr overlapped);
}

public sealed class DriverException(int error) : IOException($"PawnIO error {error}")
{
    public bool AccessDenied => error == 5;
    public bool NotInstalled => error is 2 or 3;
}
