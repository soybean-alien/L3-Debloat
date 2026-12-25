// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace L3Debloat;

/// <summary>One colour for every light on a Gigabyte board with the IT8297 controller (USB 048D:8297), including its LED headers.
/// Needs no driver or administrator rights. Never writes to the controller's flash.</summary>
public sealed class MotherboardDriver : IDisposable
{
    const string HardwareId = "vid_048d&pid_8297&col02"; // the second collection takes the lighting commands
    static readonly Guid HidInterface = new("4d1e55b2-f16f-11cf-88cb-001111000030");

    const int HeaderLights = 32, CoverLights = 6; // the header chain's length as the controller starts with; the I/O cover has six

    readonly SafeFileHandle _file;
    (uint Header, uint Cover)? _orders;

    MotherboardDriver(SafeFileHandle file) => _file = file;

    /// <summary>Opens the controller without sending it anything. Null if this PC doesn't have it.</summary>
    public static MotherboardDriver? Open()
    {
        string? path = UsbDevice.FindPath(HidInterface, HardwareId);
        if (path == null) return null;
        var file = UsbDevice.OpenFile(path);
        if (file.IsInvalid)
        {
            file.Dispose();
            throw new IOException("Can't open the motherboard's light controller.");
        }
        return new MotherboardDriver(file);
    }

    /// <summary>Null if this PC doesn't have the controller.</summary>
    public static MotherboardDriver? TryOpen()
    {
        var driver = Open();
        if (driver == null) return null;
        try { driver.Reset(); }
        catch
        {
            driver.Dispose();
            throw;
        }
        return driver;
    }

    /// <summary>Clears all eight effects, ours or another program's, and shows that.</summary>
    public void Reset()
    {
        for (byte slot = 0x20; slot <= 0x27; slot++) Send(Packet(slot));
        Send(Packet(0x28, 0xFF));
    }

    public void SetColor(Color color)
    {
        if (_orders == null)
        {
            var report = Query();
            _orders = (Order(report, 44), Order(report, 48));
        }
        foreach (var packet in ColorPackets(color, _orders.Value.Header, _orders.Value.Cover))
        {
            Send(packet);
            if (packet[1] == 0x32) Thread.Sleep(50); // the strips need a moment to switch
        }
    }

    /// <summary>Single lights take an effect. The two strips (the LED headers' chain and the I/O cover) take a colour for each light,
    /// the way the X570 AORUS MASTER's own lights were seen to change.</summary>
    public static IEnumerable<byte[]> ColorPackets(Color color, uint headerOrder, uint coverOrder)
    {
        yield return Packet(0x31); // music mode off
        yield return Packet(0x32, 0x03); // both strips take their colours from us, below
        for (int zone = 0; zone < 8; zone++)
        {
            var effect = Packet((byte)(0x20 + zone), (byte)(1 << zone));
            effect[11] = 1; // static
            effect[12] = 255; // brightness; the colour is already scaled
            (effect[14], effect[15], effect[16]) = (color.B, color.G, color.R);
            yield return effect;
        }
        yield return Packet(0x28, 0xFF); // apply to all eight zones
        foreach (var packet in Strip(0x58, HeaderLights, color, headerOrder)) yield return packet;
        foreach (var packet in Strip(0x59, CoverLights, color, coverOrder)) yield return packet;
    }

    static IEnumerable<byte[]> Strip(byte command, int lights, Color color, uint order)
    {
        for (int first = 0; first < lights; first += 19) // 19 lights fit in a packet
        {
            int count = Math.Min(19, lights - first);
            var packet = Packet(command, (byte)(first * 3));
            (packet[3], packet[4]) = ((byte)(first * 3 >> 8), (byte)(count * 3));
            for (int at = 5; count > 0; count--, at += 3)
                (packet[at + (int)(order & 0xFF)], packet[at + (int)(order >> 8 & 0xFF)], packet[at + (int)(order >> 16)]) = (color.B, color.G, color.R);
            yield return packet;
        }
    }

    /// <summary>Where a strip wants blue, green and red in a light's three bytes, from the controller's description:
    /// one position per byte, blue's in the lowest.</summary>
    static uint Order(byte[]? report, int at)
    {
        uint order = report == null ? 0 : BitConverter.ToUInt32(report, at);
        (uint blue, uint green, uint red) = (order & 0xFF, order >> 8 & 0xFF, order >> 16);
        return blue + green + red == 3 && blue != green && green != red && blue != red ? order : 0x00020100; // not set: blue, green, red
    }

    static byte[] Packet(byte command, byte argument = 0)
    {
        var packet = new byte[64];
        (packet[0], packet[1], packet[2]) = (0xCC, command, argument);
        return packet;
    }

    /// <summary>The controller's 64-byte description of itself (command 60), or null if it doesn't answer.</summary>
    public byte[]? Query()
    {
        Send(Packet(0x60));
        var report = new byte[64];
        report[0] = 0xCC;
        return HidD_GetFeature(_file, report, report.Length) ? report : null;
    }

    void Send(byte[] packet)
    {
        if (!HidD_SetFeature(_file, packet, packet.Length))
            throw new IOException($"The motherboard's light controller didn't accept a command (error {Marshal.GetLastWin32Error()}).");
    }

    public void Dispose() => _file.Dispose();

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_SetFeature(SafeFileHandle file, byte[] report, int length);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_GetFeature(SafeFileHandle file, byte[] report, int length);
}
