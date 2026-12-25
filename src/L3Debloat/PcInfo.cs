// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;
using Microsoft.Win32;

namespace L3Debloat;

public sealed record InfoSection(string Title, List<(string Name, string Value)> Rows);

/// <summary>One entry of the BIOS's hardware table (SMBIOS).</summary>
public sealed record BiosEntry(byte Type, byte[] Data, string[] Strings)
{
    /// <summary>The text a field points to; null if it is empty or a BIOS placeholder.</summary>
    public string? Text(int offset)
    {
        int index = Byte(offset);
        if (index == 0 || index > Strings.Length) return null;
        string text = Strings[index - 1].Trim();
        return text is "" or "Unknown" or "Default string" or "To be filled by O.E.M." or "00000000" ? null : text;
    }

    public int Byte(int offset) => offset < Data.Length ? Data[offset] : 0;
    public int Word(int offset) => offset + 2 <= Data.Length ? BinaryPrimitives.ReadUInt16LittleEndian(Data.AsSpan(offset)) : 0;
}

/// <summary>What the hardware is: models, serial numbers, revisions and drivers. Read once when the window opens,
/// without administrator rights. Nothing is saved or sent.</summary>
public static class PcInfo
{
    const string None = "Not reported";

    public static List<InfoSection> Read()
    {
        var bios = ReadBios();
        return [Cpu(bios), Board(bios), .. Memory(bios), Gpu(), Windows(), Drives(), Drivers()];
    }

    static InfoSection Cpu(List<BiosEntry> bios)
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        var cpu = bios.FirstOrDefault(e => e.Type == 4);
        string id = key?.GetValue("Identifier") as string ?? None; // "AMD64 Family 25 Model 33 Stepping 2"
        var rows = new List<(string, string)>
        {
            ("Model", (key?.GetValue("ProcessorNameString") as string)?.Trim() ?? None),
            ("Codename", id.Contains("Family 25 Model 33 ") ? "Vermeer" : None),
            ("Revision", id.Replace("AMD64 ", "").Replace("Intel64 ", "")),
            ("Microcode", key?.GetValue("Update Revision") is byte[] { Length: >= 4 } code ? $"{BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(code.Length - 4)):X}" : None),
            ("Serial number", cpu?.Text(0x20) ?? None),
        };
        if (cpu != null)
        {
            rows.Add(("Socket", cpu.Text(0x04) ?? None));
            rows.Add(("Cores / threads", $"{cpu.Byte(0x23)} / {cpu.Byte(0x25)}"));
            rows.Add(("Base / boost clock", $"{cpu.Word(0x16)} / {cpu.Word(0x14)} MHz"));
        }
        var caches = bios.Where(e => e.Type == 7).Select(e => $"L{(e.Word(5) & 7) + 1} {CacheSize(e.Word(9))}");
        rows.Add(("Cache", string.Join(", ", caches)));
        rows.Add(("Features", string.Join(", ", new (string Name, bool Has)[]
        {
            ("SSE4.2", Sse42.IsSupported), ("AVX", Avx.IsSupported), ("AVX2", Avx2.IsSupported), ("AVX-512", Avx512F.IsSupported),
            ("FMA", Fma.IsSupported), ("BMI2", Bmi2.IsSupported), ("AES-NI", Aes.IsSupported),
        }.Where(f => f.Has).Select(f => f.Name))));
        return new("CPU", rows);
    }

    static string CacheSize(int word)
    {
        int kb = (word & 0x7FFF) * ((word & 0x8000) != 0 ? 64 : 1);
        return kb >= 1024 ? $"{kb / 1024} MB" : $"{kb} KB";
    }

    static InfoSection Board(List<BiosEntry> bios)
    {
        var board = bios.FirstOrDefault(e => e.Type == 2);
        var firmware = bios.FirstOrDefault(e => e.Type == 0);
        return new("Motherboard",
        [
            ("Maker", board?.Text(0x04) ?? None),
            ("Model", board?.Text(0x05) ?? None),
            ("Revision", board?.Text(0x06) ?? None),
            ("Serial number", board?.Text(0x07) ?? None),
            ("BIOS version", firmware?.Text(0x05) ?? None),
            ("BIOS date", firmware?.Text(0x08) ?? None),
        ]);
    }

    static IEnumerable<InfoSection> Memory(List<BiosEntry> bios)
    {
        var modules = bios.Where(e => e.Type == 17 && e.Word(0x0C) != 0).ToList();
        var rows = new List<(string, string)> { ("Total", $"{modules.Sum(Megabytes) / 1024} GB in {modules.Count} modules") };
        foreach (var m in modules)
        {
            string type = m.Byte(0x12) switch { 0x18 => "DDR3", 0x1A => "DDR4", 0x22 => "DDR5", _ => "" };
            rows.Add(($"{m.Text(0x11)} {m.Text(0x10)}".Replace("P0 CHANNEL ", "").Trim(), $"{Megabytes(m) / 1024} GB {type}-{m.Word(0x20)}  {m.Text(0x1A)}"));
            rows.Add(("   Serial number", m.Text(0x18) ?? None));
        }
        yield return new("RAM", rows);

        static long Megabytes(BiosEntry m) => m.Word(0x0C) == 0x7FFF ? (uint)(m.Word(0x1C) | m.Word(0x1E) << 16) : m.Word(0x0C) & 0x7FFF;
    }

    static InfoSection Gpu() => new("GPU", BuiltInSensors.DescribeGpu() ?? [("Model", "No NVIDIA card found")]);

    static InfoSection Windows()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        using var secure = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
        int build = Environment.OSVersion.Version.Build;
        string name = key?.GetValue("ProductName") as string ?? "Windows";
        if (build >= 22000) name = name.Replace("Windows 10", "Windows 11"); // Windows 11 still calls itself 10 here
        var tpm = new uint[4];
        var integrity = new uint[] { 8, 0 };
        return new("Windows",
        [
            ("Version", $"{name} {key?.GetValue("DisplayVersion")}, build {build}.{key?.GetValue("UBR")}"),
            ("Secure Boot", secure?.GetValue("UEFISecureBootEnabled") is 1 ? "On" : "Off"),
            ("TPM", Tbsi_GetDeviceInfo(16, tpm) == 0 ? (tpm[1] == 2 ? "2.0" : "1.2") : "Not found"),
            ("Memory integrity", NtQuerySystemInformation(103, integrity, 8, IntPtr.Zero) == 0 ? ((integrity[1] & 0x400) != 0 ? "On" : "Off") : None),
        ]);
    }

    static InfoSection Drives()
    {
        var rows = new List<(string, string)>();
        for (int i = 0; i < 32; i++)
        {
            using var file = CreateFile($@"\\.\PhysicalDrive{i}", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); // no read or write access
            if (file.IsInvalid) continue;
            var info = new byte[1024];
            if (!DeviceIoControl(file, 0x2D1400, new byte[12], 12, info, info.Length, out _, IntPtr.Zero)) continue;
            var size = new byte[256];
            long bytes = DeviceIoControl(file, 0x700A0, null, 0, size, size.Length, out _, IntPtr.Zero) ? BitConverter.ToInt64(size, 24) : 0;
            string Field(int offset)
            {
                int start = BitConverter.ToInt32(info, offset);
                return start <= 0 || start >= info.Length ? "" : Encoding.ASCII.GetString(info, start, Math.Max(0, Array.IndexOf(info, (byte)0, start) - start)).Trim();
            }
            string bus = BitConverter.ToInt32(info, 28) switch { 7 => "USB", 11 => "SATA", 17 => "NVMe", _ => "Drive" };
            string capacity = bytes >= 1e12 ? $"{bytes / 1e12:0.#} TB" : $"{bytes / 1e9:0} GB";
            rows.Add(($"{bus} {i}", $"{Field(12)} {Field(16)}".Trim() + $"  ({capacity})"));
            rows.Add(("   Firmware / serial", $"{Field(20)} / {(Field(24) is "" ? None : Field(24))}"));
        }
        return new("Drives", rows);
    }

    static InfoSection Drivers()
    {
        var rows = new List<(string, string)>();
        foreach (var (kind, id) in new[] { ("GPU", "4d36e968"), ("Network", "4d36e972"), ("Audio", "4d36e96c"), ("Chipset", "4d36e97d") })
        {
            using var group = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Class\{{{id}-e325-11ce-bfc1-08002be10318}}");
            foreach (string name in group?.GetSubKeyNames().Where(n => n.All(char.IsDigit)) ?? [])
            {
                using var key = group!.OpenSubKey(name);
                string Text(string value) => key?.GetValue(value) as string ?? "";
                string device = Text("DriverDesc");
                bool real = Text("MatchingDeviceId") is var match && (match.StartsWith("pci", StringComparison.OrdinalIgnoreCase) || match.StartsWith("hdaudio", StringComparison.OrdinalIgnoreCase));
                if (!real || Text("ProviderName") == "Microsoft" || kind == "Chipset" && !device.StartsWith("AMD")) continue;
                string date = DateTime.TryParse(Text("DriverDate"), CultureInfo.InvariantCulture, out var d) ? $"  ({d.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)})" : "";
                rows.Add((kind, $"{device}  {Text("DriverVersion")}{date}"));
            }
        }
        return new("Drivers", rows.Distinct().ToList());
    }

    static List<BiosEntry> ReadBios()
    {
        const uint provider = 0x52534D42; // "RSMB"
        var buffer = new byte[GetSystemFirmwareTable(provider, 0, null, 0)];
        GetSystemFirmwareTable(provider, 0, buffer, (uint)buffer.Length);
        return buffer.Length < 8 ? [] : ParseBios(buffer[8..]);
    }

    public static List<BiosEntry> ParseBios(byte[] table)
    {
        var entries = new List<BiosEntry>();
        int at = 0;
        while (at + 4 <= table.Length && table[at + 1] >= 4 && at + table[at + 1] <= table.Length)
        {
            int text = at + table[at + 1], end = text;
            while (end + 1 < table.Length && (table[end] != 0 || table[end + 1] != 0)) end++;
            entries.Add(new BiosEntry(table[at], table[at..text], Encoding.Latin1.GetString(table, text, end - text).Split('\0')));
            if (table[at] == 127) break;
            at = end + 2;
        }
        return entries;
    }

    [DllImport("kernel32.dll")]
    static extern uint GetSystemFirmwareTable(uint provider, uint table, byte[]? buffer, uint size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll")]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle file, uint code, byte[]? input, int inputSize, byte[] output, int outputSize, out int got, IntPtr overlapped);
    [DllImport("tbs.dll")]
    static extern uint Tbsi_GetDeviceInfo(uint size, [Out] uint[] info);
    [DllImport("ntdll.dll")]
    static extern int NtQuerySystemInformation(int kind, [In, Out] uint[] info, int size, IntPtr got);
}
