// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Buffers.Binary;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text;

namespace L3Debloat;

/// <summary>The values are the screen's own rotate codes.</summary>
public enum Orientation { Portrait = 0, Landscape = 1, PortraitFlipped = 2, LandscapeFlipped = 3 }

/// <summary>Lian Li 8.8" Universal Screen, USB 1CBE:A088.</summary>
public sealed class ScreenDriver(IUsbPipes usb) : IDisposable
{
    public static readonly Guid InterfaceGuid = new("88BAE032-5A81-49f0-BC3D-A4FF138216D6");
    public const int Vid = 0x1CBE, Pid = 0xA088;
    const int Width = 480, Height = 1920;
    /// <summary>The most one picture can be, in bytes.</summary>
    public const int MaxImageBytes = 1024 * 1024;

    // Only these commands are ever sent. 0x96 turns the screen into a PC monitor and 0x28 writes its firmware.
    const byte CmdVersion = 0x0A, CmdRotate = 0x0D, CmdBrightness = 0x0E, CmdSetClock = 0x33, CmdStopClock = 0x34, CmdJpeg = 0x65, CmdPng = 0x66;

    static readonly byte[] Key = "slv3tuzx"u8.ToArray();

    public string? GetVersion()
    {
        var reply = Send(CmdVersion);
        return reply.Length >= 40 ? Encoding.ASCII.GetString(reply, 8, 32).TrimEnd('\0') : null;
    }

    /// <summary>Stops the screen's built-in clock and clears the overlay left by another program.</summary>
    public void Prepare()
    {
        var t = DateTime.Now;
        const byte syncOnly = 2;
        Send(CmdSetClock, [(byte)(t.Year >> 8), (byte)t.Year, (byte)t.Month, (byte)t.Day, (byte)t.Hour, (byte)t.Minute, (byte)t.Second, syncOnly]);
        Send(CmdStopClock, [0]);
        ClearOverlay();
    }

    public void ClearOverlay()
    {
        using var clear = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        ShowOverlay(RenderOverlay(clear));
    }

    public void SetBrightness(int percent) => Send(CmdBrightness, [(byte)(Math.Clamp(percent, 0, 100) / 2)]);

    public void SetOrientation(Orientation orientation) => Send(CmdRotate, [(byte)orientation]);

    public void ShowJpeg(byte[] jpeg) => SendImage(CmdJpeg, jpeg);

    /// <summary>A transparent picture as the PNG that goes over the JPEG. A landscape one is turned, in place, the way RenderJpeg turns it.
    /// The result can be more than MaxImageBytes, which the screen doesn't take.</summary>
    public static byte[] RenderOverlay(Bitmap overlay)
    {
        if (overlay.Width > overlay.Height) overlay.RotateFlip(RotateFlipType.Rotate90FlipNone);
        using var png = new MemoryStream();
        overlay.Save(png, ImageFormat.Png);
        return png.ToArray();
    }

    /// <summary>Puts a PNG from RenderOverlay over the JPEG.</summary>
    public void ShowOverlay(byte[] png) => SendImage(CmdPng, png);

    public void Dispose() => usb.Dispose();

    void SendImage(byte cmd, byte[] image)
    {
        if (image.Length > MaxImageBytes) throw new ArgumentException($"Image is {image.Length} bytes; the screen takes {MaxImageBytes}.");
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, image.Length);
        Send(cmd, length, image);
    }

    /// <summary>Sends one command and waits for its reply. A missing reply is an error, never ignored: a few more commands without
    /// their replies being read lock the screen up until its power is cut (reproduced 12/25/2026).</summary>
    byte[] Send(byte cmd, byte[]? args = null, byte[]? payload = null)
    {
        usb.Write(BuildPacket(cmd, args ?? [], payload ?? [], (uint)Environment.TickCount64));
        for (int i = 0; i < 3; i++)
        {
            var reply = usb.Read(512);
            if (reply.Length == 0) break;
            if (reply[0] == cmd) return reply;
        }
        throw new IOException($"The screen didn't answer command 0x{cmd:X2}.");
    }

    /// <summary>A 500-byte header, DES-encrypted to 504, padded to 512, with the image after it in the clear.</summary>
    public static byte[] BuildPacket(byte cmd, byte[] args, byte[] payload, uint milliseconds)
    {
        var header = new byte[500];
        header[0] = cmd;
        header[2] = 0x1A;
        header[3] = 0x6D;
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), milliseconds);
        args.CopyTo(header, 8);

        using var des = DES.Create();
        des.Key = Key;
        var packet = new byte[512 + payload.Length];
        des.EncryptCbc(header, Key, PaddingMode.PKCS7).CopyTo(packet, 0);
        packet[510] = 0xA1;
        packet[511] = 0x1A;
        payload.CopyTo(packet, 512);
        return packet;
    }

    /// <summary>Scales and crops a picture to fill the screen. The panel always takes a 480x1920 portrait JPEG.</summary>
    public static byte[] RenderJpeg(Image picture, Orientation orientation, int contrast = 100, int tone = 0)
    {
        bool landscape = orientation is Orientation.Landscape or Orientation.LandscapeFlipped;
        using var frame = landscape ? new Bitmap(Height, Width, PixelFormat.Format24bppRgb) : new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(frame))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float scale = Math.Max((float)frame.Width / picture.Width, (float)frame.Height / picture.Height);
            float w = picture.Width * scale, h = picture.Height * scale;
            g.DrawImage(picture, (frame.Width - w) / 2, (frame.Height - h) / 2, w, h);
        }
        ScreenColor.Apply(frame, contrast, tone);
        if (landscape) frame.RotateFlip(RotateFlipType.Rotate90FlipNone);

        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        for (long quality = 95; ; quality -= 10)
        {
            using var options = new EncoderParameters(1);
            options.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
            using var jpeg = new MemoryStream();
            frame.Save(jpeg, codec, options);
            if (jpeg.Length <= MaxImageBytes / 2 || quality <= 25) return jpeg.ToArray();
        }
    }
}
