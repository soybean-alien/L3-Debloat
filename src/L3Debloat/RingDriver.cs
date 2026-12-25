// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

/// <summary>Keeps the screen's 60-LED ring (USB 0416:8050) dark. There is no setting for it. "Off" is resent every second or so,
/// because the ring may light up again after sleep or a reconnect.</summary>
public sealed class RingDriver(UsbDevice usb) : IDisposable
{
    public const int Vid = 0x0416, Pid = 0x8050;
    const int LedsPerPacket = 20, Leds = 60;

    public void TurnOff()
    {
        foreach (var packet in OffPackets()) usb.Write(packet);
    }

    public static IEnumerable<byte[]> OffPackets()
    {
        for (int first = 0; first < Leds; first += LedsPerPacket)
        {
            var packet = new byte[64];
            packet[0] = 0x11;
            packet[1] = (byte)first; // the LED colours that follow stay zero: black
            yield return packet;
        }
    }

    public void Dispose() => usb.Dispose();
}
