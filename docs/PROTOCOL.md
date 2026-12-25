# USB protocol

Read from L-Connect 3's own code (slv3 1.5.0.125) for interoperability. "Untested" means not yet confirmed on hardware
by this project. Every device uses the inbox WinUSB driver, bulk OUT 0x01 and IN 0x81. BE is big-endian, LE little-endian.

| Device | USB ID | Interface GUID |
|---|---|---|
| 8.8" screen | 1CBE:A088 | 88BAE032-5A81-49f0-BC3D-A4FF138216D6 |
| Screen LED ring | 0416:8050 | 1D4B2365-4749-48EA-B38A-7C6FDDDD7E26 |
| Wireless transmitter | 0416:8040 | same as the ring |
| Wireless receiver | 0416:8041 | same as the ring |

## Screen

A 500-byte header, DES-CBC with PKCS7, key and IV `slv3tuzx`, giving 504 bytes; zero padding; `[510]=A1 [511]=1A`.
An image follows unencrypted in the same write. The 512-byte reply is plain and `[0]` repeats the command. An empty packet follows every reply; skip it, or replies pile up until the screen stops taking data.

**Read the reply to every command before sending the next.** Measured 12/25/2026: replies come within 85 ms, also for a 900 KB picture. After
several commands without reading, the screen stopped: writes failed with error 121, then even standard USB requests timed out. Only cutting its power helped.
A picture cut off partway swallows the commands after it as picture data. After 2.1 seconds without any data the screen drops it and answers `0x66` or `0x65`.
So after any failed write or missing reply: send nothing for 5 seconds, read what is left over, then start again. Never send the rest of the picture later.

Header: `[0]` command, `[2]=1A [3]=6D`, `[4..7]` milliseconds LE, arguments from `[8]`.

| Command | Meaning | Arguments |
|---|---|---|
| 0x0A | Version | reply `[8..39]` text |
| 0x0D | Orientation | 0 portrait, 1 landscape, 2 portrait 180, 3 landscape 180 |
| 0x0E | Brightness | 0..50 |
| 0x33 | Set clock | year BE, month, day, hour, minute, second, mode (2 = sync only) |
| 0x34 | Stop clock | 0 |
| 0x65 / 0x66 | JPEG background / PNG overlay | length BE; image 480x1920, up to 1 MiB |

Landscape pictures are turned 90 degrees clockwise before sending.

**Never send** 0x96 (switches the screen to PC monitor mode) or 0x28 (writes its files and firmware). Video, 0x79, has hung the screen.

## LED ring

Three plain 64-byte packets: `[0]=11 [1]=`first LED (0, 20, 40), `[4..63]` 20 LEDs, 3 bytes each, R G B (order untested).
L3 Debloat only sends all zeros (off), about once a second. **Never send** 0x20 to 0x23 (firmware).

## Wireless fans (untested)

All USB packets are 64 bytes.

**Transmitter identity:** send `11 <channel>` to the transmitter; reply `[0]=11`, `[1..6]` its address (master), `[7..10]` clock BE. Channel is 8.

**Device list:** send `10 <pages>` to the receiver; reply `[0]=10 [1]=`count, then 42-byte records from `[4]`, 10 to a page:

| Bytes | Meaning |
|---|---|
| 0-5, 6-11 | device address, master address |
| 12, 13 | channel, receiver slot |
| 18 | device type (0 = fans, FF = a transmitter) |
| 19 | fan count (10 or more: subtract 10) |
| 20-23 | ID of the lighting shown |
| 24-27 | fan types |
| 28-35 | four speeds, BE; the high 4 bits of each are flags |
| 36-39 | four PWM values |
| 41 | always 1C |

**Radio frame:** 240 bytes, sent as four packets `10 <0..3> <channel> <slot>` plus 60 bytes. Every frame starts
`12 <command>`, `[2..7]` target address, `[8..13]` master address.

| Command | Meaning | Contents |
|---|---|---|
| 0x10 | Fan speed and pairing | `[14]` slot, `[15]` channel, `[16]` position from 1 (**0 unpairs**), `[17..20]` PWM 0-255 (6 = follow motherboard) |
| 0x14 | Clock, once a second | `[46..]` date and time as for the screen |
| 0x15 | Save to the devices | target and `[14]` all FF |
| 0x20 | Lighting | `[14..17]` lighting ID, `[18]` part, `[19]` part count |

Lighting part 0 is a header, sent 4 times 20 ms apart: `[20..23]` data length BE, `[25..26]` animation frames BE,
`[27]` LED count, `[32..33]` interval BE. Later parts carry 220 bytes each at `[20..]`: R G B per LED, tinyuz-compressed.

LEDs per fan: SL V3 40, SL Infinity 44, SL V4 52, CL 24, P28 V2 9, TL 26.
