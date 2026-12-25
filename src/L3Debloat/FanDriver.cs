// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Buffers.Binary;

namespace L3Debloat;

/// <summary>One group of chained wireless fans, as listed by the receiver.</summary>
public sealed record FanGroup(byte[] Mac, byte[] MasterMac, byte Channel, byte RxType, byte DeviceType, int FanCount, uint EffectId, byte FanType, int[] Rpm, byte[] Pwm)
{
    public const int RecordSize = 42;

    public static List<FanGroup> ParseList(byte[] reply)
    {
        var groups = new List<FanGroup>();
        if (reply.Length < 4 || reply[0] != 0x10) return groups;
        for (int i = 0, at = 4; i < reply[1] && at + RecordSize <= reply.Length; i++, at += RecordSize)
        {
            var r = reply.AsSpan(at, RecordSize);
            if (r[41] != 0x1C) continue; // end marker of a valid record
            var rpm = new int[4];
            for (int f = 0; f < 4; f++) rpm[f] = (r[28 + f * 2] & 0x0F) << 8 | r[29 + f * 2]; // the high four bits are flags
            groups.Add(new FanGroup(r[..6].ToArray(), r[6..12].ToArray(), r[12], r[13], r[18],
                r[19] >= 10 ? r[19] - 10 : r[19], BinaryPrimitives.ReadUInt32BigEndian(r[20..]), r[24], rpm, r[36..40].ToArray()));
        }
        return groups;
    }

    public int Leds => FanCount * FanType switch
    {
        >= 20 and <= 26 => 40,               // SL V3
        >= 36 and <= 39 or >= 43 and <= 50 => 44, // SL Infinity
        41 or 42 or 126 or 127 => 24,        // CL
        >= 59 and <= 62 => 52,               // SL V4
        63 => 9,                             // P28 V2
        _ => 26,                             // TL
    };
}

/// <summary>
/// Lian Li wireless fans, through the USB transmitter (0416:8040) and receiver (0416:8041).
/// Controls only fans that are already paired to this transmitter.
/// </summary>
public sealed class FanDriver(UsbDevice sender, UsbDevice receiver) : IDisposable
{
    public static readonly Guid InterfaceGuid = new("1D4B2365-4749-48EA-B38A-7C6FDDDD7E26"); // also the ring's
    public const int Vid = 0x0416, SenderPid = 0x8040, ReceiverPid = 0x8041;
    public const int MinPercent = 14; // the highest minimum L-Connect uses for any fan
    public const byte FollowMotherboard = 6;
    const byte Channel = 8, Everyone = 0xFF;
    const int UploadTries = 3;

    readonly Dictionary<string, (uint Id, int Tries)> _uploads = [];
    byte[] _master = [];
    bool _saveNeeded;

    /// <summary>One round of work, called about once a second. Returns the paired fan groups.</summary>
    public List<FanGroup> Update(int? percent, Color color)
    {
        if (!ReadMaster()) return [];
        SendRadio(Channel, Everyone, ClockFrame(_master, DateTime.Now));

        var paired = ReadGroups().Where(g => g.MasterMac.SequenceEqual(_master)).OrderBy(g => Convert.ToHexString(g.Mac)).ToList();
        byte pwm = ToPwm(percent);
        bool allShown = true;
        for (int i = 0; i < paired.Count; i++)
        {
            var g = paired[i];
            if (g.DeviceType != 0 || g.FanCount is < 1 or > 4) continue;
            if (Enumerable.Range(0, g.FanCount).Any(f => Math.Abs(g.Pwm[f] - pwm) > 5))
                SendRadio(g.Channel, g.RxType, SpeedFrame(g, (byte)(i + 1), pwm));
            allShown &= UpdateColor(g, color);
        }
        if (_saveNeeded && allShown)
        {
            SendRadio(Channel, Everyone, SaveFrame(_master));
            _saveNeeded = false;
        }
        return paired.Where(g => g.DeviceType == 0 && g.FanCount > 0).ToList();
    }

    /// <summary>Uploads the colour unless the fans report they show it already. True when they do.</summary>
    bool UpdateColor(FanGroup g, Color color)
    {
        uint id = EffectId(color, g.Leds);
        if (g.EffectId == id) return true;
        string mac = Convert.ToHexString(g.Mac);
        int tries = _uploads.TryGetValue(mac, out var last) && last.Id == id ? last.Tries : 0;
        if (tries >= UploadTries) return false;
        _uploads[mac] = (id, tries + 1);

        var frames = ColorFrames(g, id, Tinyuz.SolidColor(color, g.Leds));
        for (int repeat = 0; repeat < 4; repeat++)
        {
            if (repeat > 0) Thread.Sleep(20);
            SendRadio(g.Channel, g.RxType, frames[0]);
        }
        foreach (var frame in frames.Skip(1)) SendRadio(g.Channel, g.RxType, frame);
        _saveNeeded = true;
        return false;
    }

    /// <summary>The fans report this back, so it encodes what they show: never 0, and different for every colour.</summary>
    public static uint EffectId(Color color, int leds) => (uint)((byte)leds << 24 | color.R << 16 | color.G << 8 | color.B);

    public static byte ToPwm(int? percent)
    {
        if (percent == null) return FollowMotherboard;
        int pwm = Math.Clamp(percent.Value, MinPercent, 100) * 255 / 100;
        return (byte)(pwm is >= 153 and <= 155 ? 152 : pwm); // L-Connect avoids 153-155 on CL fans
    }

    bool ReadMaster()
    {
        sender.Drain();
        sender.Write(Packet(0x11, Channel));
        var reply = sender.Read(64);
        if (reply.Length < 7 || reply[0] != 0x11 || reply.AsSpan(1, 6).IndexOfAnyExcept((byte)0) < 0) return false;
        _master = reply[1..7];
        return true;
    }

    List<FanGroup> ReadGroups()
    {
        receiver.Drain();
        receiver.Write(Packet(0x10, 1)); // one page: up to 10 devices
        var reply = new List<byte>();
        while (reply.Count < 7 * 64)
        {
            var piece = receiver.Read(64);
            if (piece.Length == 0) break;
            reply.AddRange(piece);
        }
        return FanGroup.ParseList([.. reply]);
    }

    void SendRadio(byte channel, byte rxType, byte[] frame)
    {
        foreach (var packet in SplitRadio(channel, rxType, frame)) sender.Write(packet);
    }

    static byte[] Packet(params byte[] start)
    {
        var packet = new byte[64];
        start.CopyTo(packet, 0);
        return packet;
    }

    /// <summary>A 240-byte radio frame travels to the transmitter as four 64-byte USB packets.</summary>
    public static IEnumerable<byte[]> SplitRadio(byte channel, byte rxType, byte[] frame)
    {
        for (byte i = 0; i < 4; i++)
        {
            var packet = Packet(0x10, i, channel, rxType);
            Array.Copy(frame, i * 60, packet, 4, 60);
            yield return packet;
        }
    }

    static byte[] Frame(byte command, byte[] target, byte[] master)
    {
        var frame = new byte[240];
        frame[0] = 0x12;
        frame[1] = command;
        target.CopyTo(frame, 2);
        master.CopyTo(frame, 8);
        return frame;
    }

    public static byte[] SpeedFrame(FanGroup g, byte index, byte pwm)
    {
        var frame = Frame(0x10, g.Mac, g.MasterMac);
        frame[14] = g.RxType;
        frame[15] = g.Channel;
        frame[16] = index; // 0 would unpair the fans
        frame.AsSpan(17, 4).Fill(pwm);
        return frame;
    }

    static byte[] ClockFrame(byte[] master, DateTime t)
    {
        var frame = Frame(0x14, new byte[6], master);
        new byte[] { (byte)(t.Year >> 8), (byte)t.Year, (byte)t.Month, (byte)t.Day, (byte)t.Hour, (byte)t.Minute, (byte)t.Second }.CopyTo(frame, 46);
        return frame;
    }

    static byte[] SaveFrame(byte[] master)
    {
        var frame = Frame(0x15, [Everyone, Everyone, Everyone, Everyone, Everyone, Everyone], master);
        frame[14] = Everyone;
        return frame;
    }

    /// <summary>A header frame, then the compressed colours in pieces of 220 bytes.</summary>
    public static List<byte[]> ColorFrames(FanGroup g, uint effectId, byte[] data)
    {
        int pieces = (data.Length + 219) / 220;
        var frames = new List<byte[]>();
        for (int i = 0; i <= pieces; i++)
        {
            var frame = Frame(0x20, g.Mac, g.MasterMac);
            BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(14), effectId);
            frame[18] = (byte)i;
            frame[19] = (byte)(pieces + 1);
            if (i == 0)
            {
                BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(20), data.Length);
                frame[26] = 1;            // animation frames
                frame[27] = (byte)g.Leds;
                frame[33] = 100;          // frame interval; irrelevant with one frame, but not zero
            }
            else
            {
                int at = (i - 1) * 220;
                Array.Copy(data, at, frame, 20, Math.Min(220, data.Length - at));
            }
            frames.Add(frame);
        }
        return frames;
    }

    public void Dispose()
    {
        sender.Dispose();
        receiver.Dispose();
    }
}
