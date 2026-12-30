<h1><picture><source media="(prefers-color-scheme: dark)" srcset="assets/title-dark.svg"><img src="assets/title-light.svg" alt="L3 Debloat"></picture></h1>

![L3 Debloat: 90 built-in themes, temps you can trust, checked against HWiNFO](assets/banner.png)

<p align="center"><img src="assets/L3-Debloat-Stack.svg" alt="Built with C# 81.7%, JavaScript 9.3%, Python 5.8%"></p>

A complete replacement for Lian-Li's "L-Connect 3 software utility" for the **Lian-Li branded 8.8" Universal Screen**; 90 built-in themes, built with Anthrop\c's Claude Opus 5.6 & Fable 5.2, RGB light ring around the screen is off by default, readings now reported by the most recent version of HWiNFO.

## Why it exists

The idea for this came from daily use of this screen with the stock app. I felt like the screen could display more information, appear more crisp & have brighter/dimmer & contrast selection. Themes were lacking & a pain to find new ones, temperatures were mostly all inaccurate & I wanted the Black & White theme (my favorite) to display MUCH more on the screen at once. If this sounds like something you've wished for, this app was designed for myself, but I'm sharing it with you:

| With L-Connect 3 | With L3 Debloat |
|---|---|
| **The stock app provided is lackluster.** Background services & a bundled copy of OpenRGB, to show a few numbers. On the screen this was made for, those numbers were way off, even though L-Connect 3 has [used HWiNFO's sensor kit since 2025](https://lian-li.com/l-connect3/l3-changelog/). One difference: for CPU usage it shows "CPU Utility" by default, which can read much higher | One small app in the tray. No service, no account, no network access. It reads the chips directly, with HWiNFO as the yardstick ([results](#readings-compared-with-l-connect-3)) |
| **The themes are lacking** | 90 built-in themes, designed with Anthrop\c's Claude Opus 5.6 & Fable 5.2 & way better than the stock ones from Lian Li. Plus a stats theme with 18 readings in dark or light, or your own picture |
| **There's no real off switch for the RGB ring on the screen.** You have to pick a color & turn its brightness down to 0 & that doesn't always work | The ring is off, always. That's the default & the only setting |

![Before with L-Connect 3: 7 readings on screen. After with L3 Debloat: 18 readings, in black on white & white on black](assets/before-after.png)

The before pictures use Lian Li's sample numbers. The after pictures use L3 Debloat's own readings from 12/27/2026, near idle. Temperatures & usages
turn green, yellow or red with the load ([switch points](docs/SENSORS.md#differences-from-the-original-theme)).

## Install

1. Quit L-Connect 3 first, or uninstall it: only one program can use the screen at a time. To stop it without uninstalling,
   run this in an administrator PowerShell: `Stop-Service LConnectServiceWatcher, LConnectService`
2. Download `L3-Debloat-Setup-0.1.3.exe` from [Releases](https://github.com/soybean-alien/L3-Debloat/releases) & run it. It isn't code-signed, so Windows may say it doesn't know the publisher.
3. Leave **Start L3 Debloat with Windows** ticked if you want it in the tray after every sign-in. You can change it later
   with the tick box at the bottom of the app's window.

Setup also installs [PawnIO](drivers/README.md), the small open-source driver that reads the CPU & RAM sensors, if the PC
doesn't have it. Uninstalling L3 Debloat leaves PawnIO in place, because other programs may use it; remove it from Windows'
list of installed apps. The app needs administrator rights because that driver only answers administrators.

**Minimize** & **close** both send the app to the tray, where it keeps running: it updates the numbers & keeps the ring dark.
To quit, right-click its tray icon & choose **Exit**. Do that before running Setup over an installed copy.

### If the screen stops answering

Unplug the screen's USB cable, wait 10 seconds & plug it back in. The screen can jam when a program is stopped in the
middle of sending it a picture, so quit L3 Debloat with **Exit** on its tray menu, not from Task Manager.

## What it does

- **Screen:** pick a theme from one list. Set orientation, brightness, contrast & white tone (cool to warm).
- **Screen ring:** always off.
- **Sensors:** six readings each for the GPU, RAM & CPU, on the screen & in a mini panel that stays on top of other
  windows. A reading your hardware doesn't give is taken from [HWiNFO](https://www.hwinfo.com/) if it runs & shows `--`
  if it doesn't. Details: [docs/SENSORS.md](docs/SENSORS.md).
- **PC lighting: not working as intended.** The app has a colour & brightness control for a Gigabyte motherboard, its LED
  headers & paired wireless fans, but don't count on it. This app is made for the screen.
- **Wireless fans** (already paired): one speed for all, or follow the motherboard.
- **PC info:** models, serial numbers, BIOS, firmware & driver versions in one window. Nothing is saved or sent.

It has no third-party packages. It talks to the screen, ring, lights & fans through the USB drivers Windows already uses.

## Readings compared with L-Connect 3

| Reading | L3 Debloat, idle | L-Connect 3, on record |
|---|---|---|
| CPU temperature | 52.6 °C | 62.0 °C |
| CPU usage | 5.5% | 39.0% |
| CPU power | 73.7 W | 141.7 W |
| CPU fan | 1972 RPM | 2351 RPM |
| CPU clock (fastest core) | 4423 MHz | 4570 MHz |
| CPU voltage | 1.35 V | 1.38 V |
| RAM temperature (hottest module) | 37.4 °C | 39.8 °C |
| RAM usage | 20.1% | 15.5% |
| RAM used | 12.8 GB | 9.9 GB |
| RAM free | 51.1 GB | 54.0 GB |
| RAM clock | 1067 MHz | 1788 MHz |
| RAM voltage | 1.24 V | 1.38 V |
| GPU temperature | 24.0 °C | 26.2 °C |
| GPU usage | 0% | 1% |
| GPU power | 41.3 W | 51.3 W |
| GPU fan | 2207 RPM | 1635 RPM |
| GPU clock | 687 MHz | 2745 MHz |
| GPU memory clock | 2125 MHz | 1875 MHz |

This shows the discrepancy between the two sets of numbers, not accuracy under the same load. Same PC: L3 Debloat idle on 12/25/2026,
L-Connect 3 from its own sensor file on 12/21/2026, with the CPU at 39% & the RAM at a faster speed.

L3 Debloat was also read at the same moments as HWiNFO 8.70 on 12/25/2026, at rest & with six CPU threads kept busy:
temperatures agreed within 0.3 °C & power within 2 W. CPU clock & voltage jump many times a second at rest & each program catches
a different moment. The graphics card was idle in both runs, so its readings haven't been compared under load.

Since 0.1.2 the 6 per square layout shows CAS latency, RAM speed in MT/s, the busiest core & video memory used in place of the voltages, the RAM clock in MHz & the GPU memory clock.

## Tested so far

Made & tested on one PC: Ryzen 9 5900XT, X570 AORUS MASTER, DDR4, RTX 5080, screen firmware `lianli88_0001_0023`.

| Part | State |
|---|---|
| Stats theme, live numbers, ring off | Works on the real screen |
| Installer & desktop shortcut | Works on the real PC |
| Start with Windows, in the tray | Works, checked with a restart |
| Close to the tray, Exit on the tray menu | Works on the real PC |
| 90 built-in themes | Every one is drawn with four sets of readings by the offline checks; not all looked at on the real screen |
| All 18 built-in readings | Read on the real PC. All but the three newest were compared with HWiNFO, GPU at rest only |
| Video memory used, CAS latency, busiest core (the newest) | Video memory matched NVIDIA's own tool, CAS latency matches the memory's rating; busiest core not compared |
| Readings taken from HWiNFO | Offline checks with sample values only |
| PC lighting | **Not working as intended.** The motherboard turned white, but the fans on its LED headers stayed red. Other colours & off not checked |
| Own picture, other orientations | Not tested on the real screen |
| Wireless fans | **Not tested on hardware**; written from how L-Connect behaves |

## Limits

- Controls fans already paired to the USB dongle. It doesn't pair new ones.
- Up to 10 wireless devices on one dongle.
- No screen ring, graphics card or RAM lighting, by choice. How the motherboard's works: [docs/DESKTOP-LIGHTING.md](docs/DESKTOP-LIGHTING.md).
- No video or fan curves.
- Every theme is landscape only.
- The built-in themes are still pictures, also the ones that were designed with motion. Their meters have 101 states; on the
  heaviest themes a meter keeps every 2nd to 10th state to stay small. The numbers are always exact.
- Power meters in the built-in themes are full at 400 W for the GPU & 200 W for the CPU; the Glass Cockpit theme's RAM tape assumes 64 GB.
- Lian Li's own theme pictures aren't included. The app draws its own background for the stats theme.
- Fan speed can't go below 14%.
- Built-in CPU & RAM sensors: Ryzen 3000 & 5000 desktop processors with DDR4. CPU fan also needs a
  Gigabyte board with the IT8688E chip. GPU readings need an NVIDIA card.

## Build

Needs the .NET 8 SDK & [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer.

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
dotnet run --project tests/L3Debloat.Tests
```

The first publishes the app & puts the installer in `artifacts\installer`. The second runs the offline checks, which touch no
hardware.

## Themes

Each folder in `themes/` is one theme: `background.png`, `glyphs.png` (a picture of every digit in each line's own
lettering), `meters.bin` (a picture for each state of each meter) & `theme.json` (where everything goes). The app only
puts those pictures together, so it needs no fonts & no drawing code per theme.

They are made by [tools/theme-builder](tools/theme-builder): the drawings are SVG written in JavaScript & the builder
photographs them piece by piece in headless Chrome, then checks the result against Chrome's own render. It needs Node 22
or later, Python with Pillow & NumPy, Chrome & a connection to load the fonts:

```powershell
sh tools/theme-builder/build-all.sh C:\temp\theme-work themes
```

## Declaration of GenAI usage

All ideas and decisions steered by soybean_alien in cooperation with:

### Claude Opus 5.6

- **Devices:** the screen, ring & wireless fan drivers, plus the fix for a jammed screen
- **Sensors:** the built-in readings, HWiNFO fallback & steadier CPU fan reading
- **Stats themes:** black & white versions, 6 per square layout & stop light colors
- **App:** the window, mini panel, PC info & start with Windows
- **Installer:** setup, desktop shortcut & releases
- **Branding:** the icon, banner & language panel
- **Testing:** offline checks & the HWiNFO comparison
- **README:** wording, comparison table, readings chart, before & after picture & this declaration

### Claude Fable 5.2

- **Built-in themes:** the 90 designs & the builder that turns them into pictures
- **Theme list:** loading & drawing the built-in themes in the app
- **App:** close to the tray & Exit on the tray menu
- **Stats themes:** the green, purple & red component colors
- **PC lighting:** the motherboard's own lights
- **Research:** why the fans on the LED headers stay red

### Claude Haiku 5.5

- **Research:** public facts on motherboard lighting, HWiNFO & the fan hub

## License

[GPL-3.0 License](LICENSE).

Unofficial; not affiliated with Lian Li or HWiNFO. The plain stats theme follows the layout of L-Connect's template 88006 by Lian Li; its artwork isn't included in the app & appears only in the before picture, for comparison. The compressed colour format is [tinyuz](https://github.com/sisong/tinyuz)
by HouSisong (MIT). The sensor driver is [PawnIO](https://pawnio.eu) by namazso (GPL-2.0; its modules LGPL-2.1). The built-in themes' lettering is drawn with typefaces from
[Google Fonts](https://fonts.google.com) (listed in [fonts.css](tools/theme-builder/fonts.css)) & stored as pictures.
