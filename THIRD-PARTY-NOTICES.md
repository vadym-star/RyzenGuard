# Third-party notices

RyzenGuard is licensed under the GNU General Public License v3.0 (see `LICENSE`).
The release package also contains files made by other people. They keep their own licenses.

| File | Project | License | Source |
|---|---|---|---|
| `libryzenadj.dll` | RyzenAdj 0.19.0 by FlyGoat and contributors | LGPL-3.0 | https://github.com/FlyGoat/RyzenAdj |
| `WinRing0x64.dll`, `WinRing0x64.sys` | WinRing0 (OpenLibSys) by hiyohiyo, as shipped with RyzenAdj | Modified BSD | https://github.com/QCute/WinRing0 (mirror of the original OpenLibSys) |
| `inpoutx64.dll` | InpOut32/x64 by Highrez (Phil Gibbs), as shipped with RyzenAdj | Freeware, free for personal and commercial use | https://www.highrez.co.uk/downloads/inpout32/ |

RyzenGuard loads these files at run time and does not modify them. `build.ps1` downloads them from the official
RyzenAdj release; you can replace `libryzenadj.dll` with your own build of RyzenAdj at any time.

## Not shipped, used at run time

- **NVIDIA Management Library (`nvml.dll`)** comes with the NVIDIA driver and is only loaded if it is installed.
- **Lenovo firmware interfaces** (`LENOVO_GAMEZONE_DATA`, `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD` WMI classes and the
  `\\.\EnergyDrv` driver) are part of Lenovo's BIOS and drivers. RyzenGuard only calls them; no Lenovo code is included.

## Thanks

The knowledge behind several features comes from these open-source projects. No code was copied from them.

- [LenovoLegionLinux](https://github.com/johnfanv2/LenovoLegionLinux) (GPL-2.0): the fan controller register map
  (`model_v0`) used by the experimental fan control on the Legion 5 15ACH6H.
- [Lenovo Legion Toolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit) (GPL-3.0): how the Lenovo WMI
  interfaces and the battery charge mode codes behave.
- [RyzenAdj](https://github.com/FlyGoat/RyzenAdj) and [Ryzen Controller](https://gitlab.com/ryzen-controller-team/ryzen-controller):
  CPU power limits on AMD Ryzen mobile processors.

## A note about WinRing0

WinRing0 is an old driver with a known vulnerability (CVE-2020-14979): any program on the PC could use it to read and
write hardware while it is loaded. Some antivirus programs, including Microsoft Defender on some systems, flag it as
`HackTool` or a vulnerable driver. RyzenAdj, Ryzen Controller, Universal x86 Tuning Utility and many other tools use the
same driver. If this risk is not acceptable for you, do not use RyzenGuard.
