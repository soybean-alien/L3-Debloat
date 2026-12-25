# Desktop lighting

## How L-Connect does it

L-Connect has no driver for these lights. Its service starts a bundled copy of OpenRGB with `--server` and sends it
colours over TCP port 6742 on this PC. On this PC OpenRGB finds:

| Lights | Reached through |
|---|---|
| X570 AORUS MASTER (I/O cover, chipset, LED headers) | USB HID, 048D:8297 |
| MSI RTX 5080 SUPRIM LIQUID | The NVIDIA driver's I2C access, address 0x68 |
| 4 G.Skill RAM modules (ENE controller) | SMBus, addresses 0x71 to 0x74, through the PawnIO driver |

Commands L-Connect uses: 1101 selects "Direct" mode, 1050 sends the LED colours.

## How L3 Debloat does it

Without OpenRGB. OpenRGB's public source was read for the protocol facts below; none of its code is used.

Only the motherboard is controlled. It needs no driver and no administrator rights. Graphics card and RAM lighting are
left out by choice; the RAM would have needed a kernel driver.

### Motherboard

64-byte HID feature reports to the second collection (usage page FF89, usage CC). All start with `CC`.

| Bytes | Meaning |
|---|---|
| `CC 20..27 00` | Clear an effect slot |
| `CC 31 00` | Music mode off |
| `CC 32 03` | The two strips take a colour for each light from the PC, not from an effect; wait 50 ms |
| `CC 20+zone 1<<zone`, `[11]=01`, `[12]=`brightness, `[14..16]=` B G R | One colour for one single light, sent for zones 0 to 7 |
| `CC 28 FF` | Apply |
| `CC 58` (LED headers' chain, 32 lights) and `CC 59` (I/O cover, 6 lights): `[2..3]=` first byte LE, `[4]=` byte count, `[5..]=` 3 bytes a light, at most 19 lights a packet | A colour for each light of a strip |

The order of the three bytes is the strip's own: the answer to `CC 60` gives it at `[44]` for the headers and `[48]` for the I/O cover
(position of blue, green and red, one byte each). This board reports blue-green-red and red-green-blue.

Seen on the X570 AORUS MASTER on 12/24/2026: with a colour for each light, the board's own lit heatsink turned white, from the test program and then from the app. Whether an effect
alone would also have changed it wasn't checked. Ten fans reported to be on an LED header followed neither an effect nor a colour for each light.
They also stayed red when L-Connect's own OpenRGB, run alone as a local server, set the header strip to 300 white lights
(12/24/2026). On 12/25/2026 L-Connect itself, started again, sent a static colour to the header strip and the fans stayed red as well,
although the user reports they once followed L-Connect. So the cause is outside software (wiring or a fan hub); which isn't known yet. 300 white lights were also sent
on the second strip (`CC 59`); the result of that wasn't reported.

**Not used:** `CC 5E` (saves to flash).
