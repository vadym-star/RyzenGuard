<p align="center">
  <img src="docs/logo.png" width="96" alt="RyzenGuard logo">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  Keeps your AMD Ryzen laptop's power limits, performance modes and fans the way <b>you</b> set them.<br>
  For laptops whose firmware keeps resetting everything and gives you no manual controls.
</p>

<p align="center">
  <b>English</b> ·
  <a href="docs/README.ru.md">Русский</a> ·
  <a href="docs/README.uk.md">Українська</a> ·
  <a href="docs/README.pl.md">Polski</a> ·
  <a href="docs/README.bg.md">Български</a> ·
  <a href="docs/README.zh-CN.md">简体中文</a> ·
  <a href="docs/README.es.md">Español</a> ·
  <a href="docs/README.pt-BR.md">Português</a> ·
  <a href="docs/README.de.md">Deutsch</a>
</p>

<p align="center">
  <img src="docs/dashboard.png" width="820" alt="RyzenGuard dashboard">
</p>

## Why

Many gaming laptops run their CPU much hotter than they need to. Tools like RyzenAdj can lower the power limits,
but the firmware quietly puts its own values back every time you switch modes, plug in the charger or wake the
laptop. You end up re-applying limits by hand all day.

RyzenGuard sits in the tray, reads the limits back from the CPU every few seconds and restores yours the moment the
firmware resets them. Around that it adds the controls that some laptops simply do not expose: performance modes
without a working Fn+Q, fan control, GPU options and a battery charge limit.

## Features

| | Any AMD Ryzen laptop | Lenovo Legion / IdeaPad (extra) |
|---|---|---|
| CPU power limits (STAPM, Fast, Slow) and temperature limit, restored after every reset | ✅ | ✅ |
| Three profiles (Quiet / Balanced / Performance), each with its own limits | ✅ Windows power modes | ✅ Lenovo modes, same as Fn+Q |
| Per-app rules: switch mode while a game or app is running | ✅ | ✅ + fans at max |
| Live CPU temperature and power, 2-minute chart | ✅ | ✅ |
| Choose which GPU each app uses | ✅ | ✅ |
| NVIDIA GPU stats and core clock limit | ✅ with an NVIDIA GPU | ✅ |
| GPU power limit (cTGP + Dynamic Boost), MUX switch (hybrid / discrete only) | | ✅ |
| Fan speeds, fans at maximum, boost fans when hot | | ✅ |
| Your own fixed fan speeds and fan curve | | 🧪 Legion 5 15ACH6H only, experimental |
| Battery: conservation, rapid charge, custom charge limit (60–100%) | | ✅ |
| Battery health and charge cycles | ✅ | ✅ |

RyzenGuard detects what your laptop supports and hides everything else.

<p align="center">
  <img src="docs/performance.png" width="410" alt="Performance modes">
  <img src="docs/gpu.png" width="410" alt="GPU page">
  <img src="docs/fans.png" width="410" alt="Fans page">
  <img src="docs/battery.png" width="410" alt="Battery page">
</p>

## Supported hardware

- **CPU:** AMD Ryzen mobile processors supported by [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj):
  Ryzen 2000/3000 (Raven Ridge, Picasso), 4000 (Renoir), 5000 (Lucienne, Cezanne), 6000 (Rembrandt), 7020
  (Mendocino), 7040 (Phoenix), 8040 (Hawk Point), 7045 (Dragon Range), Ryzen AI 300 (Strix Point, Krackan Point),
  Ryzen AI Max (Strix Halo), 9000HX (Fire Range).
  Intel CPUs are not supported.
- **OS:** Windows 10 or 11, 64-bit. .NET Framework 4.8 is already part of Windows.
- **GPU features:** any NVIDIA GPU with a current driver. AMD and Intel GPUs still work for the per-app GPU choice.
- **Lenovo features:** Lenovo laptops that have the Legion / IdeaPad firmware interfaces (the ones Lenovo Vantage uses).

### Tested on

| Laptop | CPU | GPU | Status |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU), BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | Everything, including experimental fan control |

Got it running on another laptop? Please open an issue with your model and what works, so it can go on this list.

## Install

1. Download the latest `RyzenGuard-x.y.z.zip` from [Releases](../../releases).
2. Unpack it into a folder you will keep, for example `C:\Tools\RyzenGuard`. Keep all files together: the drivers
   must sit next to `RyzenGuard.exe`.
3. Run `RyzenGuard.exe` and accept the admin prompt. RyzenGuard needs admin rights to talk to the CPU.
4. In **Settings**, turn on **Launch with Windows**. It starts hidden in the tray, with admin rights and no prompt.

### First run

Nothing changes on your laptop until you say so. On the first start RyzenGuard reads the limits your laptop already
uses and shows them as the starting values of every profile. Change them on the Dashboard or in Performance and press
**Apply**. From that moment it keeps your limits.

A sensible start for a 45 W gaming laptop that runs too hot: **25–30 W** sustained, the same for boost, and a
**temperature limit of 83–88 °C**. Lower power means a cooler, quieter laptop; above about 35 W most laptops only get
hotter without getting faster.

## Safety

- **Limits are not permanent.** Everything RyzenGuard sets is gone after a reboot or when you exit it. If something
  feels wrong, exit RyzenGuard and restart the laptop.
- **Temperature limits.** AMD rates these CPUs for up to 95–105 °C. Setting the limit lower is always safe; setting it
  above your laptop's factory value is your own decision.
- **WinRing0 driver.** RyzenAdj talks to the CPU through the WinRing0 driver, which has a known vulnerability
  (CVE-2020-14979). Some antivirus programs, including Microsoft Defender on some systems, flag it as a hack tool. Many
  tuning tools use the same driver. Read [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) before you decide.
- **Experimental fan control** writes straight to the laptop's embedded controller. The register map is only known
  for the Legion 5 15ACH6H, so the option does not even appear on other models, and on that model it is off until you
  turn it on in Settings. Manual fan modes have an overheat guard: above 92 °C CPU or 90 °C GPU the fans go to maximum.
  On the test laptop, changing fan and GPU settings repeatedly under full gaming load once caused a hard reset. Do not
  experiment with fan settings in the middle of a game you care about.

## Build from source

You need the [.NET SDK](https://dotnet.microsoft.com/download) (6.0 or newer) on Windows.

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` downloads RyzenAdj from its official release, builds the app and puts a ready folder and zip in `dist\`.

For UI work without admin rights or hardware: `dotnet build src -c Preview`, then
`src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` renders every page to PNG with demo data
(add `--generic` for a laptop without Lenovo features).

## How it works

- **CPU limits** through `libryzenadj.dll` (P/Invoke). A timer reads the power table back every few seconds and
  re-applies your values if they differ; a power-state change (charger, sleep) triggers an immediate check.
- **Lenovo modes, fans, GPU power, MUX** through Lenovo's WMI classes in `root\WMI` (`LENOVO_GAMEZONE_DATA`,
  `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD`). Full fan speed and custom GPU power only work in Lenovo's Custom mode, so
  RyzenGuard switches to it when needed and keeps your CPU limits.
- **Battery** through Lenovo's `\\.\EnergyDrv` driver. The custom limit is conservation mode toggled at your
  percentage.
- **Other laptops:** performance modes use the Windows power mode slider, temperatures come from the CPU and NVML.
- **UI** in WPF on .NET Framework 4.8. The window is destroyed when you close it to the tray, so in the background
  RyzenGuard uses about 0.3% of one CPU core and around 12 MB of memory.

## FAQ

**How do I stop my Lenovo Legion from resetting the CPU power limits?**
Lenovo firmware restores its own STAPM, Fast and Slow limits whenever you switch modes with Fn+Q, plug in the charger
or wake the laptop. Tools like RyzenAdj or Ryzen Controller apply your limits once, so they get lost. RyzenGuard reads
the limits back every few seconds (every 5 s by default, adjustable) and re-applies yours as soon as they change.

**Is RyzenGuard an alternative to Ryzen Controller or Universal x86 Tuning Utility?**
For keeping power limits on an AMD Ryzen laptop, yes. It uses the same RyzenAdj library, but stays in the tray and
restores the limits automatically. It also adds Lenovo performance modes, fan control, GPU options and a battery charge
limit, so on a Lenovo laptop it can also replace Lenovo Vantage or Legion Space for daily use.

**How is it different from Lenovo Legion Toolkit?**
Legion Toolkit is a great tool for Lenovo laptops. It can change CPU power limits only on models whose firmware has a
Custom mode with power settings. RyzenGuard sets the limits directly through RyzenAdj on any supported AMD Ryzen CPU,
including older Legions without that option, and also works on non-Lenovo laptops.

**My Fn+Q key does not work. How do I change the Lenovo performance mode?**
Open RyzenGuard and pick Quiet, Balanced or Performance on the Dashboard, the Performance page or in the tray menu. It
switches the same firmware mode as Fn+Q.

**How do I lower the TDP / power limit of a Ryzen laptop to stop overheating?**
Set the sustained (STAPM), boost (Fast) and long boost (Slow) power to a lower value, for example 25–30 W on a 45 W
CPU, and press Apply. RyzenGuard keeps those values even when the firmware tries to reset them.

**How do I limit battery charging to 80% on a Lenovo laptop?**
Open the Battery page and choose Custom limit. RyzenGuard pauses charging at your limit (60–100%) and resumes 3% below
it. Lenovo's own conservation mode (about 60%) and rapid charge are there too.

**Does it work on Intel laptops?**
No. CPU power limits use RyzenAdj, which only supports AMD Ryzen mobile processors.

**Does it make my laptop faster?**
It lets you choose. Lower limits give a cooler, quieter laptop that does not throttle; higher limits give more
performance until the cooling runs out. On the test laptop, raising the limit from 25 W to 30 W gave about 10% more FPS
in a CPU-bound game, while 35 W gave nothing more than extra heat.

## Contributing

Pull requests and forks are welcome, especially:

- support for more laptops (other Lenovo generations, ASUS, HP, MSI);
- fan controller maps for more models, with a way to verify them safely;
- translations of the app itself.

If you add support for a model, please include how you tested it.

## License

[GPL-3.0](LICENSE). Third-party components and credits: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

RyzenGuard is not affiliated with AMD, Lenovo or NVIDIA. Use it at your own risk.
