# Sensor driver files

L3 Debloat reads the CPU and RAM sensors through [PawnIO](https://pawnio.eu), an open-source driver signed by Microsoft.
These files are the official, unmodified releases by namazso. L3 Debloat itself is separate GPL-3.0-licensed software that
only talks to the driver.

| File | What it is | Version | License | Source |
|---|---|---|---|---|
| `PawnIO_setup.exe` | Installs the driver. Run it once | 2.2.0 | GPL-2.0 with an exception | [PawnIO](https://github.com/namazso/PawnIO), [release](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) |
| `AMDFamily17.bin` | Reads Ryzen processors | 0.2.12 | LGPL-2.1 | [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules/tree/0.2.12) |
| `SmbusPIIX4.bin` | Reads the RAM modules | 0.2.12 | LGPL-2.1 | same |
| `LpcIO.bin` | Reads the motherboard's monitoring chip | 0.2.12 | LGPL-2.1 | same |

SHA-256:

- `PawnIO_setup.exe`: `1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032`
- `AMDFamily17.bin`: `dae74615761b78bdf064dfb3e136252ddcc6fc727d88f14738d0e5800d427a91`
- `SmbusPIIX4.bin`: `91f9b4b1c39e3d399ce48477a89d8f6bd3e58a2241064a4daec3a1513dff56e5`
- `LpcIO.bin`: `b3896a1cab0d808fca31fe2ebcae045d59dac690da87b17c858bb8da357eb45e`
