# Sensors

## How L-Connect does it

Read from L-Connect 3's decompiled code; none of that code is used here.

```
sensor chips -> HWiNFO's driver -> HWiNFO64.dll -> LConnectService (once a second) -> theme numbers -> USB screen
```

- L-Connect doesn't read sensors itself. It ships `HWiNFO64.dll`, HWiNFO's paid developer kit, and loads it inside
  `LConnectService`, a Windows service.
- At start it lists every sensor and picks a default for each value by its HWiNFO name. Each second it re-reads the
  chosen ones.
- RAM usage is the exception: it comes from Windows, not HWiNFO.
- The theme is a background picture plus 17 text items, each tied to a value such as `GPUTEMP`. The background goes
  to the screen once as a JPEG; the numbers follow as a transparent PNG.

| Value | HWiNFO names L-Connect uses |
|---|---|
| CPU temperature | CPU (Tctl/Tdie), CPU Package |
| CPU usage | Total CPU Utility |
| CPU power | CPU Package Power |
| GPU temperature | GPU Temperature |
| GPU usage | GPU Core Load, GPU Utilization |
| GPU power | GPU Power, Total Graphics Power (TGP) |

## How L3 Debloat does it

The goal is to read the same chips HWiNFO reads, with L3 Debloat's own code, so nothing else has to run. HWiNFO's own
code and driver are closed source and aren't used, copied or taken apart.

| Readings | Source |
|---|---|
| All six GPU readings | The NVIDIA driver (`nvml.dll`) |
| CPU usage, busiest core; RAM usage, used, free | Windows' own counters |
| CPU temperature, power, clock; RAM clock, CAS latency | The processor's registers, PawnIO module `AMDFamily17` |
| RAM temperature | The sensor on each memory module (SMBus), PawnIO module `SmbusPIIX4` |
| CPU fan | The motherboard's monitoring chip (IT8688E), PawnIO module `LpcIO` |

PawnIO is an open-source driver signed by Microsoft. It only runs small signed modules, and needs administrator rights.
L3 Debloat only reads through it: it never changes a voltage, clock or fan. It takes the same locks as other monitoring
programs, so both can run at once. Unknown processors and monitoring chips are left alone.

### On other hardware: HWiNFO

Readings this PC's chips don't give are taken from HWiNFO when it runs. A built-in reading always wins.

```
sensor chips -> HWiNFO (your own copy) -> registry -> L3 Debloat -> USB screen
```

HWiNFO can copy chosen readings to `HKCU\SOFTWARE\HWiNFO64\VSB` as `Sensor0`, `Label0`, `Value0`, `ValueRaw0` and so
on. L3 Debloat reads that key once a second. HWiNFO's other output, shared memory, switches itself off after 12 hours
in the free version, so it isn't used. If no value changes for 30 seconds, the screen shows `--`.

`HWiNFO64.dll` belongs to L-Connect's licence and isn't used or copied. HWiNFO isn't included either: install it from
its own site.

## Setting up HWiNFO (only if readings are missing)

HWiNFO is closed source, so it can't be cut down itself. These settings leave only what's needed running.

1. Start HWiNFO with **Sensors-only** ticked.
2. In the sensor window open the settings, then the **HWiNFO Gadget** tab. Tick **Enable reporting to Gadget**.
3. Select each reading below and tick **Report value in Gadget**. Don't rename them: L3 Debloat finds them by name.

| GPU | RAM | CPU |
|---|---|---|
| GPU Temperature | every DIMM temperature | CPU (Tctl/Tdie), or CPU Package on Intel |
| GPU Core Load | Physical Memory Load | Total CPU Usage |
| GPU Power | Physical Memory Used | CPU Package Power |
| GPU Fan1, GPU Fan2 (the RPM ones) | Physical Memory Available | CPU (the RPM one, on the motherboard's sensor) |
| GPU Clock | Memory Clock | every Core Clock |
| GPU Memory Allocated, or GPU D3D Memory Dedicated on AMD | | |

4. In the general settings, turn on auto start and minimize on startup, and leave Shared Memory Support off.

L3 Debloat's window names any reading it doesn't have.

## Reading the numbers

- With several memory modules, GPU fans or CPU cores, the highest value is shown.
- RAM speed is in megatransfers per second (MT/s): twice the real clock, because DDR memory transfers twice per clock. DDR4-3600 shows about 3600.
- BUSIEST CORE is the usage of the busiest thread of any core. One full thread of 32 adds only about 3% to CPU usage.
- VRAM USED includes the part the NVIDIA driver keeps for itself, so it reaches the card's full size when memory runs out.
- RAM has no power reading, because DDR4 modules have no power sensor. CAS latency (CL) is shown instead: how many memory clocks a read takes to
  start. It is the timing in use, not the one on the module's label, and doesn't come from HWiNFO.

## Differences from the original theme

- **Stats** keeps the original layout, in light (the original) or dark. The GPU's lower card shows GPU usage; the original shows
  video memory use there, which is why it doesn't follow GPU load. RAM gets a small extra line for temperature.
- **Stats, 6 per square** keeps the theme's three squares, with six cards in each. Fans are in RPM and core clocks in MHz; those units
  are left off the screen to make room for large numbers.
- In that version, each temperature and usage changes colour like a stop light:

  | | Green | Yellow | Red |
  |---|---|---|---|
  | CPU temperature | below 70 °C | 70 to 84 °C | 85 °C and up |
  | GPU temperature | below 70 °C | 70 to 79 °C | 80 °C and up |
  | RAM temperature | below 50 °C | 50 to 59 °C | 60 °C and up |
  | CPU usage | below 50% | 50 to 84% | 85% and up |
  | GPU usage | 1 to 49%, no colour at 0% | 50% and up | never, as games normally use all of it |
  | RAM usage | below 70% | 70 to 89% | 90% and up |

- The text uses Agency FB (or Bahnschrift), scaled to match, because the theme's font belongs to L-Connect.
